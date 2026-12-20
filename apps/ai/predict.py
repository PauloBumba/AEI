"""Motor de previsão AEI v0 — estima intenção de voto a partir de AttentionMetrics.

Método (honesto, documentado):
  score_candidato = Σ engagement × (1 + sentimento)   por janela recente
  % estimado      = score / Σ scores × 100
  incerteza       = ±f(nº publicações) — poucos dados = intervalo largo
  cenários        = 1º turno / 2º turno / disputado (probabilidades somam ~1)

Limitações assumidas: atenção ≠ voto; sem sondagens ainda; sem população
provincial (GeographicUnits.population por preencher) → agregação nacional.

Uso: .venv/bin/python predict.py
"""
import json, math, psycopg2
from datetime import datetime, timezone

PG = dict(host="localhost", port=5433, dbname="aei", user="aei", password="aei_dev_password")
MODEL_NAME, MODEL_VERSION = "aei-attention-v0", "0.1.0"

def main():
    conn = psycopg2.connect(**PG); cur = conn.cursor()
    now = datetime.now(timezone.utc)

    # modelo preditivo (cria se não existir)
    cur.execute('SELECT "Id" FROM "PredictionModels" WHERE "Name"=%s AND "Version"=%s',
                (MODEL_NAME, MODEL_VERSION))
    row = cur.fetchone()
    if row: model_id = row[0]
    else:
        cur.execute('''INSERT INTO "PredictionModels" ("Name","Version","Methodology","IsActive")
                       VALUES (%s,%s,%s,true) RETURNING "Id"''',
                    (MODEL_NAME, MODEL_VERSION,
                     "score=engagement*(1+sentimento) sobre AttentionMetrics 24h; "
                     "percentagem nacional; incerteza por volume de publicações; "
                     "sem sondagens/população provincial ainda (v0)"))
        model_id = cur.fetchone()[0]

    # eleição alvo = 2027
    cur.execute('SELECT "Id","Year" FROM "Elections" WHERE "Year"=2027')
    election_id, election_year = cur.fetchone()

    # candidatos: nome lowercase → id
    cur.execute('SELECT "Id","FullName" FROM "Candidates"')
    cand = {name.lower(): cid for cid, name in cur.fetchall()}

    # sinais: AttentionMetrics das últimas 24h por entidade
    cur.execute('''SELECT "EntityReference","PublicationsCount","TotalEngagement","SentimentScore"
                   FROM "AttentionMetrics"
                   WHERE "WindowStart" >= %s AND "EntityType"='candidate' ''',
                ((now.replace(hour=0, minute=0, second=0, microsecond=0)).isoformat(),))
    signals = {}
    for ref, pubs, eng, sent in cur.fetchall():
        s = signals.setdefault(ref, {"pubs": 0, "eng": 0, "sent_weighted": 0.0, "sent_sum": 0.0})
        s["pubs"] += pubs or 0; s["eng"] += eng or 0
        if sent is not None:
            s["sent_weighted"] += sent * (eng or 0); s["sent_sum"] += eng or 0

    # score por candidato
    scores = {}
    for ref, s in signals.items():
        cid = cand.get(ref)
        if not cid: continue
        sentiment = (s["sent_weighted"] / s["sent_sum"]) if s["sent_sum"] else 0.0
        scores[cid] = {"pubs": s["pubs"], "eng": s["eng"],
                       "score": s["eng"] * max(0.05, 1 + sentiment)}
    total = sum(v["score"] for v in scores.values()) or 1.0

    # run + estimativas + cenários
    snapshot = {"window_hours": 24, "candidates_with_signal": len(scores),
                "method": "engagement*(1+sentiment)", "limitations": "sem sondagens; sem população provincial"}
    cur.execute('INSERT INTO "PredictionRuns" ("ModelId","ElectionId","RunAt","InputSnapshot") VALUES (%s,%s,%s,%s) RETURNING "Id"',
                (model_id, election_id, now.isoformat(), json.dumps(snapshot)))
    run_id = cur.fetchone()[0]

    estimates = []
    for cid, v in sorted(scores.items(), key=lambda x: -x[1]["score"]):
        pct = v["score"] / total * 100
        # incerteza: ±15pp base, reduz com volume (máx ~1500 pubs → ±5pp)
        margin = max(5.0, 15.0 - min(10.0, v["pubs"] / 150.0))
        note = (f"baseado em {v['pubs']} publicações, engagement {v['eng']:,}; "
                f"atenção≠voto; sem sondagens — incerteza alta" if v["pubs"] < 100
                else f"{v['pubs']} publicações; calibração inicial")
        cur.execute('''INSERT INTO "PredictionEstimates"
          ("RunId","CandidateId","ProvinceCode","PointEstimate","LowerBound","UpperBound","UncertaintyNote")
          VALUES (%s,%s,NULL,%s,%s,%s,%s)''',
          (run_id, cid, round(pct, 2), round(max(0, pct - margin), 2),
           round(min(100, pct + margin), 2), note))
        estimates.append((cid, pct, margin, v["pubs"]))

    # cenários: probabilidade de cada candidato ficar em 1º / 2º / disputed
    ranked = sorted(estimates, key=lambda x: -x[1])
    if ranked:
        top = ranked[0][1]
        # concentração do topo define probabilidade de 1º turno
        p1 = min(0.75, max(0.15, (top - 20) / 60)) if len(ranked) > 1 else 0.5
        scenarios = [
            ("Vitória no 1º turno", f"candidato líder com {top:.0f}% estimado supera 50% efetivo", round(p1, 2)),
            ("2º turno", "dois candidatos à frente disputam a 2ª volta", round(1 - p1 - 0.15, 2)),
            ("Resultado disputado/inesperado", "abstenção, eventos ou dados insuficientes invertem", 0.15),
        ]
        for name, assum, prob in scenarios:
            cur.execute('INSERT INTO "PredictionScenarios" ("RunId","Name","Assumptions","Probability") VALUES (%s,%s,%s,%s)',
                        (run_id, name, assum, prob))

    conn.commit()

    # saída legível
    cur.execute('SELECT "FullName" FROM "Candidates" WHERE "Id"=ANY(%s)', ([c for c, *_ in estimates],))
    names = {r[0]: r for r in cur.fetchall()}
    id2name = {c: n for (c, *_), n in zip(estimates, [r[0] for r in names.values()])} if False else {}
    cur.execute('SELECT "Id","FullName" FROM "Candidates"')
    id2name = dict(cur.fetchall())
    print(f"═══ PREVISÃO {election_year} — run #{run_id} (modelo {MODEL_NAME} v{MODEL_VERSION}) ═══\n")
    print(f"{'Candidato':32s} {'% estimado':>10s} {'intervalo':>18s} {'pubs':>5s}")
    for cid, pct, margin, pubs in estimates:
        print(f"{id2name.get(cid,'?')[:30]:32s} {pct:9.1f}%  [{max(0,pct-margin):5.1f}–{min(100,pct+margin):5.1f}]  {pubs:5d}")
    print("\nCenários:")
    cur.execute('SELECT "Name","Probability" FROM "PredictionScenarios" WHERE "RunId"=%s', (run_id,))
    for name, prob in cur.fetchall(): print(f"  {name:38s} {prob*100:.0f}%")
    print("\nNOTA: atenção social ≠ intenção de voto. Sem sondagens nem população provincial,")
    print("esta é uma estimativa exploratória de baixa confiança — incerteza declarada.")
    conn.close()

if __name__ == "__main__":
    main()
