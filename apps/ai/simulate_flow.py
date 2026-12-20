"""Simulação do pipeline AEI de ponta a ponta — sem credenciais das redes.

Fase 1 COLETA   : gera publicações sintéticas angolanas → normalizer real → Kafka aei.social.raw.v1
Fase 2 WORKER   : consome Kafka → INSERT em lote no Postgres → sentimento → entity-link → AttentionMetrics
Fase 3 VERIFICA : contagens, API, Redis

Uso:
  AEI_KAFKA_BOOTSTRAP=localhost:9093 .venv/bin/python simulate_flow.py [--n 40]
  Com Gemini (opcional, só amostra): AEI_GEMINI_API_KEY=... .venv/bin/python simulate_flow.py --n 20 --gemini 10
"""
from __future__ import annotations
import argparse, json, random, sys, time, urllib.request, uuid
from datetime import datetime, timedelta, timezone

sys.path.insert(0, "aei_collectors")
from aei_collectors.kafka_producer import AeiKafkaProducer
from aei_collectors.kafka_events import raw_event
from aei_collectors.models import Platform, SocialContent, ContentType, EngagementMetrics
from aei_collectors.normalizer import (
    normalize_facebook, normalize_youtube, normalize_x, normalize_tiktok,
)

PG = dict(host="localhost", port=5433, dbname="aei", user="aei", password="aei_dev_password")
KAFKA = "localhost:9093"
TOPIC = "aei.social.raw.v1"
RUN = uuid.uuid4().hex[:8]

random.seed(42)

# ---------- Conteúdo sintético realista (campanha 2027) ----------
CANDIDATES = [
    ("João Lourenço", ["presidente", "jl", "irmão do presidente"]),
    ("Adalberto Costa Júnior", ["acalanto", "acj", "adalberto"]),
    ("Benedito Daniel", ["benny", "dionísio"]),
    ("Nimi Ya Simbi", ["nimi", "falecido" ]),
    ("Florbela Malaquias", ["flor", "fnla" ]),
]
TOPICS = ["economia", "fome", "corrupção", "estradas", "água", "luz", "emprego", "saúde", "educação", "juventude"]
POS = ["grande", "bom", "ótimo", "vencedor", "futuro", "desenvolvimento", "paz", "trabalho", "vitória", "honesto", "forte"]
NEG = ["corrupção", "roubo", "crise", "fome", "mentira", "fracasso", "ditadura", "pobreza", "desastre", "vergonha"]
PLACES = ["Luanda", "Benguela", "Huíla", "Cabinda", "Bengo", "Malanje", "Huambo", "Cuando"]

def gen_text() -> str:
    cand = random.choice(CANDIDATES)
    topic = random.choice(TOPICS)
    place = random.choice(PLACES)
    mood = random.random()
    if mood < 0.45:
        s = f"{random.choice(POS).capitalize()} discurso de {cand[0]} em {place}: fala de {topic} e promete mudanças reais para Angola."
    elif mood < 0.8:
        s = f"{random.choice(NEG).capitalize()} de novo em {place}! {cand[0]} não resolve {topic}. O povo está cansado."
    else:
        s = f"Opinião sobre {topic} em {place}: vamos ver o que {cand[0]} apresenta no programa. Mérito à democracia."
    return s

def gen_raw(platform: str, i: int) -> dict:
    """Item com shape da API real de cada plataforma (o que o coletor receberia)."""
    text = gen_text()
    now = datetime.now(timezone.utc)
    ext_id = f"sim-{RUN}-{platform}-{i}"
    if i % 10 == 0:  # 10% duplicados propositais → testa dedup
        ext_id = f"sim-{RUN}-{platform}-{i-1}"
    eng = {"likes": random.randint(0, 5000), "comments": random.randint(0, 800),
           "shares": random.randint(0, 1200), "views": random.randint(0, 50000)}
    if platform == "facebook":
        return {"id": ext_id, "message": text,
                "created_time": (now - timedelta(hours=random.randint(1, 72))).isoformat(),
                "permalink_url": f"https://fb.com/{ext_id}",
                "reactions": {"summary": {"total_count": eng["likes"]}},
                "comments": {"summary": {"total_count": eng["comments"]}},
                "shares": {"count": eng["shares"]}}
    if platform == "youtube":
        return {"id": {"videoId": ext_id},
                "snippet": {"title": text[:60], "description": text,
                            "publishedAt": (now - timedelta(hours=random.randint(1, 72))).isoformat(),
                            "channelId": f"UC{ext_id}"},
                "statistics": {"viewCount": str(eng["views"]), "likeCount": str(eng["likes"]),
                               "commentCount": str(eng["comments"])}}
    if platform == "x":
        return {"id": ext_id, "text": text,
                "author_id": f"user-{random.randint(1,500)}",
                "created_at": (now - timedelta(hours=random.randint(1, 72))).isoformat(),
                "public_metrics": {"like_count": eng["likes"], "retweet_count": eng["shares"],
                                   "reply_count": eng["comments"], "impression_count": eng["views"]}}
    return {"id": ext_id, "desc": text, "create_time": (now - timedelta(hours=random.randint(1, 72))).isoformat(),
            "author": {"unique_id": f"criador{random.randint(1,200)}"},
            "statistics": {"digg_count": eng["likes"], "comment_count": eng["comments"],
                           "share_count": eng["shares"], "play_count": eng["views"]}}

NORMALIZERS = {"facebook": normalize_facebook, "youtube": normalize_youtube,
               "x": normalize_x, "tiktok": normalize_tiktok}
PLATFORM_DB = {"facebook": "Facebook", "tiktok": "TikTok", "youtube": "YouTube", "x": "X (Twitter)"}

# ---------- Fase 1: COLETA → KAFKA ----------
def fase_coleta(n: int) -> int:
    print(f"\n═══ FASE 1 · COLETA (simulada → Kafka {TOPIC}) ═══")
    prod = AeiKafkaProducer(bootstrap=KAFKA)
    total = 0
    for plat, norm in NORMALIZERS.items():
        t0 = time.time()
        for i in range(n):
            item = norm(gen_raw(plat, i), source_ref=f"sim:{RUN}")
            topic, env = raw_event(item, correlation_id=RUN)
            prod.send(topic, env, key=f"{plat}:{item.external_content_id}")
            total += 1
        print(f"  {plat:9s}: {n} publicações → {time.time()-t0:.1f}s")
    prod.close()
    print(f"  TOTAL: {total} eventos no Kafka\n")
    return total

# ---------- Fase 2: WORKER → POSTGRES ----------
def _sentiment_heuristic(text: str) -> tuple[float, str]:
    t = (text or "").lower()
    pos = sum(t.count(w) for w in POS); neg = sum(t.count(w) for w in NEG)
    score = (pos - neg) / max(pos + neg, 1)
    label = "positive" if score > 0.15 else "negative" if score < -0.15 else "neutral"
    return round(max(-1, min(1, score)), 3), label

def _sentiment_gemini(texts: list[str]) -> dict[str, tuple[float, str]] | None:
    """Classificação via Google AI Studio (Gemini) — opcional."""
    import os, urllib.request
    key = os.environ.get("AEI_GEMINI_API_KEY")
    if not key: return None
    prompt = ("Para cada texto, responda APENAS JSON {\"i\": score(-1..1), \"l\": \"positive|negative|neutral\"}. "
              "Textos: " + json.dumps(texts, ensure_ascii=False))
    url = f"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={key}"
    body = json.dumps({"contents": [{"parts": [{"text": prompt}]}]}).encode()
    try:
        r = urllib.request.urlopen(urllib.request.Request(url, data=body,
            headers={"Content-Type": "application/json"}), timeout=30)
        out = json.loads(r.read())["candidates"][0]["content"]["parts"][0]["text"]
        arr = json.loads(out[out.find("["):out.rfind("]")+1]) if "[" in out else json.loads(out)
        return {str(i): (float(x.get("i",0)), x.get("l","neutral")) for i,x in enumerate(arr)}
    except Exception as e:
        print(f"  ⚠ Gemini falhou ({e}) — fallback heurística")
        return None

def fase_worker(expected: int, batch: int = 100, gemini_sample: int = 0):
    print(f"\n═══ FASE 2 · WORKER (Kafka → Postgres) ═══")
    import psycopg2
    from kafka import KafkaConsumer
    conn = psycopg2.connect(**PG); conn.autocommit = False
    cur = conn.cursor()

    # mapa plataforma → Id
    cur.execute('SELECT "Id","Name" FROM "SocialPlatforms"')
    plat_id = {}
    for rid_, name in cur.fetchall():
        plat_id[name.lower().split(" ")[0].replace("(twitter)", "").strip()] = rid_
    plat_id["x"] = plat_id.get("x (twitter)", plat_id.get("x"))

    cur.execute('SELECT "Id","FullName" FROM "Candidates"')
    cand_names = [(cid, name.lower()) for cid, name in cur.fetchall()]

    consumer = KafkaConsumer(TOPIC, bootstrap_servers=KAFKA, group_id=f"sim-worker-{RUN}",
                             auto_offset_reset="earliest", enable_auto_commit=False,
                             consumer_timeout_ms=15000)
    pubs, metas = [], {}
    t0 = time.time()
    for msg in consumer:
        env = json.loads(msg.value)
        if env.get("CorrelationId") != RUN:   # só mensagens DESTE run
            continue
        p = env.get("Payload", {})
        plat = p.get("platform", "")
        pubs.append((plat_id.get(plat, 1), p.get("external_content_id"), p.get("external_author_id"),
                     p.get("content_type", "post"), p.get("text_content"), p.get("description"),
                     p.get("published_at"), p.get("collected_at") or datetime.now(timezone.utc).isoformat(),
                     p.get("original_url"), (p.get("engagement") or {}).get("likes"),
                     (p.get("engagement") or {}).get("shares"), (p.get("engagement") or {}).get("views"),
                     (p.get("engagement") or {}).get("comments"), "pt", f"sim:{RUN}",
                     env.get("EventId"), p.get("content_hash"), False))
        if len(pubs) >= expected: break
    consumer.close()
    print(f"  consumidas {len(pubs)} mensagens em {time.time()-t0:.1f}s")

    # INSERT em lote (lotes de `batch`) — ON CONFLICT = dedup real
    ins_sql = '''INSERT INTO "SocialPublications"
      ("PlatformId","ExternalContentId","ExternalAuthorId","ContentType","TextContent","Description",
       "PublishedAt","CollectedAt","OriginalUrl","Likes","Shares","Views","Comments","Language",
       "SourceReference","RawPayloadReference","ContentHash","IsDuplicate")
      VALUES (%s,%s,%s,%s,%s,%s,%s,%s,%s,%s,%s,%s,%s,%s,%s,%s,%s,%s)
      ON CONFLICT ("PlatformId","ExternalContentId") DO NOTHING'''
    t0 = time.time(); inserted = 0
    for i in range(0, len(pubs), batch):
        chunk = pubs[i:i+batch]
        cur.executemany(ins_sql, chunk)
        inserted += cur.rowcount if cur.rowcount > 0 else 0
        conn.commit()
    print(f"  INSERT SocialPublications: {len(pubs)} tentadas → {time.time()-t0:.2f}s")

    # buscar ids das publicações deste run
    cur.execute('''SELECT s."Id", s."PlatformId", s."TextContent", s."Likes", s."Shares", s."Views", s."Comments"
                   FROM "SocialPublications" s WHERE s."SourceReference" = %s''', (f"sim:{RUN}",))
    rows = cur.fetchall()
    print(f"  publicações no run: {len(rows)}")

    # sentimento (heurística; Gemini opcional numa amostra)
    gem = _sentiment_gemini([r[2] or "" for r in rows[:gemini_sample]]) if gemini_sample else None
    model = "gemini-2.0-flash" if gem else "heuristic-pt-v1"
    analyses, links, stats = [], [], {}
    for idx, (rid, pid, text, likes, shares, views, comments) in enumerate(rows):
        if gem and str(idx) in gem:
            score, label = gem[str(idx)]
        else:
            score, label = _sentiment_heuristic(text or "")
        analyses.append((rid, "sentiment", json.dumps({"score": score, "label": label}), 0.8, model,
                         datetime.now(timezone.utc).isoformat()))
        tl = (text or "").lower()
        for cid, cname in cand_names:
            if cname.split()[0] in tl or any(w in tl for w in [cname.split()[-1]] if len(cname.split()[-1]) > 4):
                links.append((rid, "candidate", cname, 0.9, "keyword-match"))
                st = stats.setdefault(cname, {"n": 0, "eng": 0, "sent": []})
                st["n"] += 1; st["eng"] += (likes or 0)+(shares or 0)+(views or 0)+(comments or 0); st["sent"].append(score)
                break

    cur.executemany('INSERT INTO "ContentAnalyses" ("PublicationId","AnalysisType","ResultJson","Confidence","ModelVersion","AnalyzedAt") VALUES (%s,%s,%s,%s,%s,%s)', analyses)
    cur.executemany('INSERT INTO "PublicationEntityLinks" ("PublicationId","EntityType","EntityReference","Confidence","Method") VALUES (%s,%s,%s,%s,%s)', links)

    # agregação → AttentionMetrics (janela = última hora)
    now = datetime.now(timezone.utc); ws = now.replace(minute=0, second=0, microsecond=0)
    for cname, st in stats.items():
        cur.execute('''INSERT INTO "AttentionMetrics"
          ("Scope","EntityType","EntityReference","WindowStart","WindowEnd","PublicationsCount","TotalEngagement","SentimentScore")
          VALUES (%s,%s,%s,%s,%s,%s,%s,%s)''',
          ("national", "candidate", cname, ws, now, st["n"], st["eng"],
           round(sum(st["sent"])/len(st["sent"]),3)))
    conn.commit()
    print(f"  ContentAnalyses: {len(analyses)} | EntityLinks: {len(links)} | AttentionMetrics: {len(stats)} candidatos")
    print(f"  modelo de sentimento: {model}\n")
    conn.close()

# ---------- Fase 3: VERIFICAÇÃO ----------
def fase_verificacao():
    print("═══ FASE 3 · VERIFICAÇÃO ═══")
    import psycopg2, redis
    conn = psycopg2.connect(**PG); cur = conn.cursor()
    cur.execute('SELECT count(*) FROM "SocialPublications" WHERE "SourceReference"=%s', (f"sim:{RUN}",))
    print(f"  SocialPublications do run {RUN}: {cur.fetchone()[0]}")
    cur.execute('''SELECT "EntityReference","PublicationsCount","TotalEngagement","SentimentScore"
                   FROM "AttentionMetrics" WHERE "WindowStart" >= now() - interval '2 hours'
                   ORDER BY "TotalEngagement" DESC LIMIT 8''')
    print("  AttentionMetrics (últimas 2h):")
    for r in cur.fetchall(): print(f"    {r[0]:28s} pubs={r[1]:3d} eng={r[2]:>9,} sent={r[3]:+.3f}")
    conn.close()
    r = redis.Redis(host="localhost", port=6380)
    print(f"  Redis keys aei:*: {sorted(r.scan_iter('aei:*'))}")
    print("\n  → vê no Adminer :8082 · Kafbat :8080 (tópico aei.social.raw.v1) · RabbitMQ :15672")

if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--n", type=int, default=40, help="publicações por plataforma")
    ap.add_argument("--gemini", type=int, default=0, help="nº de textos p/ classificar via Gemini (amostra)")
    a = ap.parse_args()
    total = fase_coleta(a.n)
    fase_worker(total, gemini_sample=a.gemini)
    fase_verificacao()
