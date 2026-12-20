"""Worker NLP do AEI — análise automática de publicações via cadeia AiProviders.

Lê a cadeia de providers da tabela AiProviders (admin define a ordem):
  Enabled ORDER BY Priority → tenta cada um → falha regista LastError
  e passa ao próximo (fallback real, não morre no primeiro erro).

Hoje implementado: gemini (cloud, GEMINI_API_KEY/AEI_GEMINI_API_KEY).
Ollama/gpt ficam na cadeia mas sem adapter → skipped com LastError.

Fluxo: publicações sem análise 'sentiment' de provider real
       → batch → Gemini → ContentAnalyses (sentiment + topic)
       → atualiza TokensUsedThisMonth/LastUsedAt/LastError no provider.

Uso: .venv/bin/python nlp_worker.py --once --limit 40
     .venv/bin/python nlp_worker.py            # loop contínuo
"""
import argparse, json, os, time
import psycopg2, urllib.request
from datetime import datetime, timezone

PG = dict(host="localhost", port=5433, dbname="aei", user="aei", password="aei_dev_password")
GEMINI_URL = ("https://generativelanguage.googleapis.com/v1beta/models/"
              "gemini-2.0-flash:generateContent")
BATCH = 15          # textos por chamada
SLEEP_S = 2.0       # respiro entre chamadas (rate limit generoso)


def gemini_key():
    return os.environ.get("AEI_GEMINI_API_KEY") or os.environ.get("GEMINI_API_KEY") or os.environ.get("GOOGLE_API_KEY")


def analyze_batch(texts, key):
    """Devolve {idx: {score,label,theme}} ou levanta exceção."""
    numbered = "\n".join(f"{i}. {t[:400]}" for i, t in enumerate(texts))
    prompt = (
        "Eres analista de sentimento para política angoleña. Para cada texto "
        "devuelve JSON array [{\"i\":número,\"score\":-1..1,\"label\":\"positive|negative|neutral\","
        "\"theme\":\"tema corto en portugués\"}]. Sé conciso y objetivo.\n\n" + numbered
    )
    url = f"{GEMINI_URL}?key={key}"
    body = json.dumps({
        "contents": [{"parts": [{"text": prompt}]}],
        "generationConfig": {"temperature": 0.1, "responseMimeType": "application/json"},
    }).encode()
    req = urllib.request.Request(url, data=body, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=90) as r:
        payload = json.loads(r.read())
    raw = payload["candidates"][0]["content"]["parts"][0]["text"]
    data = json.loads(raw)
    return {int(d["i"]): d for d in data if isinstance(d, dict) and "i" in d}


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
            for pid, name, kind, model, prio, en, budget, used, last_err in usable:
                if name != "gemini-2.0-flash" or not key:
                    touch_provider(cur, pid, False, "sem adapter/key", 0); conn.commit()
                    continue
                try:
                    res = analyze_batch(texts, key)
                    tokens = sum(len(t) for t in texts) // 4
                    for idx, pub in enumerate(batch):
                        d = res.get(idx)
                        if not d: continue
                        score = max(-1.0, min(1.0, float(d.get("score", 0))))
                        payload = json.dumps({"score": score, "label": d.get("label", "neutral"),
                                              "theme": d.get("theme", "")})
                        cur.execute('''INSERT INTO "ContentAnalyses"
                            ("PublicationId","AnalysisType","ResultJson","Confidence","ModelVersion","AnalyzedAt")
                            VALUES (%s,'sentiment',%s,0.8,%s,now())
                            ON CONFLICT DO NOTHING''', (pub[0], payload, args.model_version))
                        # tema separado (AnalysisType='topic')
                        cur.execute('''INSERT INTO "ContentAnalyses"
                            ("PublicationId","AnalysisType","ResultJson","Confidence","ModelVersion","AnalyzedAt")
                            VALUES (%s,'topic',%s,0.8,%s,now())
                            ON CONFLICT DO NOTHING''',
                            (pub[0], json.dumps({"topic": d.get("theme", "")}), args.model_version))
                    touch_provider(cur, pid, True, None, tokens)
                    conn.commit()
                    done += len(batch); success = True
                    print(f"  batch {i//BATCH+1}: {len(res)}/{len(batch)} analisados ({name})")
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
