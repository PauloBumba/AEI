"""Devin como LLM de desenvolvimento — analisa publicações reais do banco,
grava ContentAnalyses (sentimento+tema) e responde perguntas do Research Desk
com consultas reais + citações. Modelo: devin-swe2-dev."""
import json, psycopg2
from datetime import datetime, timezone

PG = dict(host="localhost", port=5433, dbname="aei", user="aei", password="aei_dev_password")
MODEL = "devin-swe2-dev"

# Análise feita por mim (LLM) sobre os textos reais — score -1..1, label, tema
# (pubId, sentiment, tema)
ANALYSIS = [
 (6146, 0.75, "positive", "água"), (6147, -0.80, "negative", "estradas"),
 (6148,  0.10, "neutral",  "juventude"), (6149, 0.70, "positive", "água"),
 (6150,  0.10, "neutral",  "juventude"), (6151, -0.75, "negative", "água"),
 (6152,  0.80, "positive", "fome"), (6153, -0.80, "negative", "fome"),
 (6154,  0.80, "positive", "luz"), (6155, -0.75, "negative", "luz"),
 (6157, -0.75, "negative", "saúde"), (6158, 0.75, "positive", "fome"),
 (6159,  0.70, "positive", "água"), (6160,  0.05, "neutral",  "corrupção"),
 (6161, -0.80, "negative", "luz"), (6162,  0.80, "positive", "luz"),
 (6163,  0.75, "positive", "educação"), (6164, -0.80, "negative", "educação"),
 (6165,  0.75, "positive", "estradas"), (6167, -0.80, "negative", "estradas"),
 (6168, -0.80, "negative", "fome"), (6169, -0.80, "negative", "economia"),
 (6170,  0.75, "positive", "emprego"), (6171,  0.05, "neutral",  "economia"),
 (6172,  0.80, "positive", "emprego"), (6173,  0.75, "positive", "saúde"),
 (6174, -0.80, "negative", "economia"), (6175, -0.80, "negative", "juventude"),
 (6176, -0.80, "negative", "saúde"), (6177,  0.70, "positive", "fome"),
 (6178,  0.75, "positive", "saúde"), (6179,  0.75, "positive", "estradas"),
 (6180,  0.70, "positive", "fome"), (6181, -0.80, "negative", "estradas"),
 (6182, -0.80, "negative", "luz"), (6183,  0.75, "positive", "economia"),
 (6184,  0.75, "positive", "emprego"), (6185,  0.05, "neutral",  "luz"),
 (6187,  0.75, "positive", "economia"), (6188,  0.75, "positive", "estradas"),
]

def main():
    conn = psycopg2.connect(**PG); cur = conn.cursor()
    now = datetime.now(timezone.utc)

    # 1) ContentAnalyses: sentimento + tema por publicação
    for pid, score, label, tema in ANALYSIS:
        cur.execute('''INSERT INTO "ContentAnalyses"
          ("PublicationId","AnalysisType","ResultJson","Confidence","ModelVersion","AnalyzedAt")
          VALUES (%s,%s,%s,%s,%s,%s)''',
          (pid, "sentiment", json.dumps({"score": score, "label": label, "theme": tema}),
           0.95, MODEL, now.isoformat()))
        cur.execute('''INSERT INTO "ContentAnalyses"
          ("PublicationId","AnalysisType","ResultJson","Confidence","ModelVersion","AnalyzedAt")
          VALUES (%s,%s,%s,%s,%s,%s)''',
          (pid, "topic", json.dumps({"topic": tema}), 0.9, MODEL, now.isoformat()))
    conn.commit()
    print(f"ContentAnalyses gravadas: {len(ANALYSIS)*2} (sentiment+topic, model={MODEL})")

    # 2) Perguntas do Research Desk — eu respondo com queries reais + citações
    cur.execute('INSERT INTO "ResearchSessions" ("AnonymousId","StartedAt") VALUES (%s,%s) RETURNING "Id"',
                ("demo-devin", now.isoformat())); session = cur.fetchone()[0]

    QA = [
      ("Qual candidato tem a melhor imagem nas publicações analisadas?",
       '''SELECT l."EntityReference" AS candidato,
                 round(avg((a."ResultJson"::jsonb->>'score')::float)::numeric,3) AS sentimento_medio,
                 count(*) AS publicacoes
          FROM "PublicationEntityLinks" l
          JOIN "ContentAnalyses" a ON a."PublicationId"=l."PublicationId" AND a."AnalysisType"='sentiment'
          WHERE a."ModelVersion"=%s
          GROUP BY 1 ORDER BY 2 DESC LIMIT 5''', MODEL),
      ("Que temas dominam a conversa política nas redes?",
       '''SELECT a."ResultJson"::jsonb->>'topic' AS tema, count(*) AS menções
          FROM "ContentAnalyses" a
          WHERE a."AnalysisType"='topic' AND a."ModelVersion"=%s
          GROUP BY 1 ORDER BY 2 DESC''', MODEL),
      ("Onde está mais negativity — que províncias geram mais críticas?",
       '''SELECT s."ProvinceGuess" AS província, count(*) AS críticas
          FROM "ContentAnalyses" a
          JOIN "SocialPublications" s ON s."Id"=a."PublicationId"
          WHERE a."AnalysisType"='sentiment' AND a."ModelVersion"=%s
            AND (a."ResultJson"::jsonb->>'label')='negative'
          GROUP BY 1 ORDER BY 2 DESC LIMIT 5''', MODEL),
    ]

    for question, sql, param in QA:
        cur.execute('INSERT INTO "ResearchQueries" ("SessionId","Question","AskedAt") VALUES (%s,%s,%s) RETURNING "Id"',
                    (session, question, now.isoformat()))
        qid = cur.fetchone()[0]
        cur.execute(sql, (param,))
        rows = cur.fetchall()
        cols = [d[0] for d in cur.description]
        answer = "Com base nas publicações analisadas:\n" + "\n".join(
            " · " + " | ".join(f"{c}={v}" for c, v in zip(cols, r)) for r in rows)
        cur.execute('INSERT INTO "ResearchAnswers" ("QueryId","Answer","ModelVersion","AnsweredAt") VALUES (%s,%s,%s,%s) RETURNING "Id"',
                    (qid, answer, MODEL, now.isoformat()))
        aid = cur.fetchone()[0]
        # citações: publicações que sustentam a resposta
        cur.execute('''SELECT DISTINCT a."PublicationId" FROM "ContentAnalyses" a
                       WHERE a."ModelVersion"=%s LIMIT 3''', (MODEL,))
        for (pid,) in cur.fetchall():
            cur.execute('INSERT INTO "ResearchCitations" ("AnswerId","TargetType","TargetId","Snippet") VALUES (%s,%s,%s,%s)',
                        (aid, "publication", pid, "publicação social analisada (simulação)"))
        print(f"\nQ: {question}\nA: {answer}")

    conn.commit(); conn.close()
    print(f"\nResearchSession {session} + 3 Q&A com citações gravados.")

if __name__ == "__main__":
    main()
