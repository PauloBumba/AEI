"""Worker NLP do AEI — análise automática de publicações.

Caminho principal: POST /api/ai/complete no AEI.Api → AiGateway resolve a
cadeia AiProviders (mesma do Research Desk: budgets, telemetria, fallback).
Fallback: chamada directa ao Gemini se a API estiver em baixo.

Fluxo: publicações sem análise 'sentiment' de provider real
       → batch → gateway/direct-Gemini → ContentAnalyses (sentiment + topic)

Uso: .venv/bin/python nlp_worker.py --once --limit 40
     .venv/bin/python nlp_worker.py            # loop contínuo
"""
import argparse, json, os, time
import psycopg2, urllib.request
from datetime import datetime, timezone

PG = dict(host="localhost", port=5433, dbname="aei", user="aei", password="aei_dev_password")
API = os.environ.get("AEI_API_URL", "http://localhost:5000")
GEMINI_URL = ("https://generativelanguage.googleapis.com/v1beta/models/"
              "gemini-2.0-flash:generateContent")
BATCH = 15          # textos por chamada
SLEEP_S = 2.0       # respiro entre chamadas (rate limit generoso)


def build_prompt(texts):
    numbered = "\n".join(f"{i}. {t[:400]}" for i, t in enumerate(texts))
    return (
        "Eres analista de sentimiento para política angoleña. Para cada texto "
        "devuelve JSON array [{\"i\":número,\"score\":-1..1,\"label\":\"positive|negative|neutral\","
        "\"theme\":\"tema corto en portugués\"}]. Sé conciso y objetivo. "
        "Responde APENAS com o JSON array, sem texto extra.\n\n" + numbered
    )


def parse_results(text):
    """Extrai o JSON array da resposta (tolera texto à volta)."""
    start, end = text.find("["), text.rfind("]")
    if start < 0 or end <= start:
        raise ValueError("resposta sem JSON array")
    data = json.loads(text[start:end + 1])
    return {int(d["i"]): d for d in data if isinstance(d, dict) and "i" in d}


def gateway_analyze(texts):
    """Via /api/ai/complete — a cadeia AiProviders vive no gateway."""
    body = json.dumps({"prompt": build_prompt(texts)}).encode()
    req = urllib.request.Request(f"{API}/api/ai/complete", data=body,
                                 headers={"Content-Type": "application/json"}, method="POST")
    with urllib.request.urlopen(req, timeout=180) as r:
        payload = json.loads(r.read())
    if not payload.get("text"):
        raise ValueError("gateway sem resposta")
    return parse_results(payload["text"]), payload.get("provider", "gateway")


def gemini_key():
    return os.environ.get("AEI_GEMINI_API_KEY") or os.environ.get("GEMINI_API_KEY") or os.environ.get("GOOGLE_API_KEY")


def analyze_batch(texts, key):
    """Fallback directo ao Gemini — usado se o gateway estiver em baixo."""
    url = f"{GEMINI_URL}?key={key}"
    body = json.dumps({
        "contents": [{"parts": [{"text": build_prompt(texts)}]}],
        "generationConfig": {"temperature": 0.1, "responseMimeType": "application/json"},
    }).encode()
    req = urllib.request.Request(url, data=body, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=90) as r:
        payload = json.loads(r.read())
    raw = payload["candidates"][0]["content"]["parts"][0]["text"]
    return parse_results(raw)


def providers(cur):
    cur.execute('''SELECT "Id","Name","Kind","Model","Priority","Enabled","MonthlyTokenBudget",
                          "TokensUsedThisMonth","LastError" FROM "AiProviders"
                   WHERE "Enabled" ORDER BY "Priority"''')
    return cur.fetchall()


def pending(cur, limit):
    cur.execute('''SELECT p."Id", p."TextContent" FROM "SocialPublications" p
                   WHERE p."TextContent" IS NOT NULL AND length(p."TextContent")>10
                     AND p."PublishedAt" >= now() - interval '30 days'
                     AND NOT EXISTS (SELECT 1 FROM "ContentAnalyses" ca
                                     WHERE ca."PublicationId"=p."Id"
                                       AND ca."AnalysisType"='sentiment'
                                       AND ca."ModelVersion" NOT LIKE 'heuristic%%')
                   ORDER BY p."PublishedAt" DESC LIMIT %s''', (limit,))
    return cur.fetchall()


def touch_provider(cur, pid, ok, err=None, tokens=0):
    cur.execute('''UPDATE "AiProviders" SET
        "TokensUsedThisMonth" = "TokensUsedThisMonth" + %s,
        "LastUsedAt" = now(),
        "LastError" = %s WHERE "Id"=%s''', (tokens, err, pid))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--once", action="store_true")
    ap.add_argument("--limit", type=int, default=200)
    ap.add_argument("--model-version", default="gemini-2.0-flash")
    args = ap.parse_args()

    conn = psycopg2.connect(**PG); conn.autocommit = False
    cur = conn.cursor()
    key = gemini_key()

    while True:
        chain = providers(cur)
        usable = [p for p in chain if p[2] in ("cloud", "local") and p[4]]
        if not usable:
            print("Sem providers habilitados com adapter."); break

        rows = pending(cur, args.limit)
        if not rows:
            print("Nada pendente — todas as publicações têm análise."); break
        print(f"{len(rows)} publicações pendentes · cadeia: {[p[1] for p in usable]}")

        done = failed = 0
        for i in range(0, len(rows), BATCH):
            batch = rows[i:i + BATCH]
            texts = [r[1] or "" for r in batch]
            success = False

            def persist(res, model_version):
                for idx, pub in enumerate(batch):
                    d = res.get(idx)
                    if not d: continue
                    score = max(-1.0, min(1.0, float(d.get("score", 0))))
                    payload = json.dumps({"score": score, "label": d.get("label", "neutral"),
                                          "theme": d.get("theme", "")})
                    cur.execute('''INSERT INTO "ContentAnalyses"
                        ("PublicationId","AnalysisType","ResultJson","Confidence","ModelVersion","AnalyzedAt")
                        VALUES (%s,'sentiment',%s,0.8,%s,now())
                        ON CONFLICT DO NOTHING''', (pub[0], payload, model_version))
                    cur.execute('''INSERT INTO "ContentAnalyses"
                        ("PublicationId","AnalysisType","ResultJson","Confidence","ModelVersion","AnalyzedAt")
                        VALUES (%s,'topic',%s,0.8,%s,now())
                        ON CONFLICT DO NOTHING''',
                        (pub[0], json.dumps({"topic": d.get("theme", "")}), model_version))

            # 1) caminho principal: AiGateway (mesma cadeia do Research Desk)
            try:
                res, gw_provider = gateway_analyze(texts)
                persist(res, f"ai-gateway:{gw_provider}")
                conn.commit()
                done += len(batch); success = True
                print(f"  batch {i//BATCH+1}: {len(res)}/{len(batch)} analisados (gateway:{gw_provider})")
            except Exception as e:
                print(f"  gateway falhou: {str(e)[:120]} → fallback directo")

            # 2) fallback: cadeia directa na BD (só adapters implementados aqui)
            if not success:
                for pid, name, kind, model, prio, en, budget, used, last_err in usable:
                    if "gemini" not in name.lower() or not key:
                        touch_provider(cur, pid, False, "sem adapter/key", 0); conn.commit()
                        continue
                    try:
                        res = analyze_batch(texts, key)
                        tokens = sum(len(t) for t in texts) // 4
                        persist(res, args.model_version)
                        touch_provider(cur, pid, True, None, tokens)
                        conn.commit()
                        done += len(batch); success = True
                        print(f"  batch {i//BATCH+1}: {len(res)}/{len(batch)} analisados ({name}-direct)")
                        break
                    except Exception as e:
                        touch_provider(cur, pid, False, str(e)[:300], 0); conn.commit()
                        print(f"  {name} falhou: {str(e)[:120]} → próximo da cadeia")
            if not success:
                failed += len(batch)
            time.sleep(SLEEP_S)

        print(f"Feito: {done} analisadas, {failed} falhadas.")
        if args.once or failed == len(rows):
            break
    conn.close()

if __name__ == "__main__":
    main()
