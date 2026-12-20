"""Motor de previsão AEI v0.3 — atenção ponderada por população + âncora de sondagens.

Método:
  1. Atenção: por província, atenção[c,p] = Σ pubs engagement×(1+sentimento);
     score_att[c] = Σ_p share[c,p] × pop[p]/pop_total  (como v0.2)
  2. Sondagem: poll_share[c] = % na sondagem mais recente (PollingResults)
  3. Blend: final[c] = w_poll×poll_share + (1−w_poll)×att_share
     w_poll = min(0.65, sample/2000 × recência) — sondagem grande e recente
     domina; sem sondagens → w_poll=0 (cai para v0.2)
  4. Incerteza por volume; cenários como antes

Fontes: SocialPublications×EntityLinks×ContentAnalyses×Provinces.Population
       + PollingSurveys/PollingResults (âncora)

Limitações: sondagens escassas em Angola; ProvinceGuess=estimativa IA;
atenção≠voto; blend linear simples (v0.3 — sem modelo de conversão).

Uso: .venv/bin/python predict.py
"""
import json, psycopg2
from datetime import datetime, timezone, timedelta

PG = dict(host="localhost", port=5433, dbname="aei", user="aei", password="aei_dev_password")
MODEL_NAME, MODEL_VERSION = "aei-attention-v0", "0.4.0"
WINDOW_DAYS = 7

def main():
    conn = psycopg2.connect(**PG); cur = conn.cursor()
    now = datetime.now(timezone.utc)
    since = (now - timedelta(days=WINDOW_DAYS)).isoformat()

    # modelo preditivo
    cur.execute('SELECT "Id" FROM "PredictionModels" WHERE "Name"=%s AND "Version"=%s',
                (MODEL_NAME, MODEL_VERSION))
    row = cur.fetchone()
    if row: model_id = row[0]
    else:
        cur.execute('''INSERT INTO "PredictionModels" ("Name","Version","Methodology","IsActive")
                       VALUES (%s,%s,%s,true) RETURNING "Id"''',
                    (MODEL_NAME, MODEL_VERSION,
                     "score=Σ_prov share×pop/pop_total; "
                     "províncias sem sinal social → prior=resultado 2022; "
                     "blend com sondagem: w=min(0.65,sample/2000×recência); "
                     "fontes: ProvinceGuess×EntityLinks×Analyses×Population + PollingResults + OfficialResults2022"))
        model_id = cur.fetchone()[0]

    cur.execute('SELECT "Id","Year" FROM "Elections" WHERE "Year"=2027')
    election_id, election_year = cur.fetchone()

    cur.execute('SELECT "Id","FullName" FROM "Candidates"')
    cand = {name.lower(): cid for cid, name in cur.fetchall()}

    # população por nome de província (ProvinceGuess guarda o nome)
    cur.execute('SELECT "Name","Population" FROM "Provinces" WHERE "Population" IS NOT NULL')
    pop = {name.lower(): p for name, p in cur.fetchall() if p}
    total_pop = sum(pop.values())

    # atenção por (província, candidato) — uma análise de sentimento por publicação
    # (preferência: devin-swe2-dev > heurística; mais recente em caso de empate)
    cur.execute('''
        SELECT p."ProvinceGuess", l."EntityReference",
               COUNT(DISTINCT p."Id") AS pubs,
               SUM((p."Likes" + p."Comments" + p."Shares"*2 + p."Views"/100.0)
                   * (1 + GREATEST(-1.0, LEAST(1.0,
                       COALESCE((a."ResultJson"::jsonb->>'score')::float, 0))))) AS score
        FROM "SocialPublications" p
        JOIN "PublicationEntityLinks" l
             ON l."PublicationId"=p."Id" AND l."EntityType"='candidate'
        LEFT JOIN LATERAL (
            SELECT "ResultJson" FROM "ContentAnalyses" ca
            WHERE ca."PublicationId"=p."Id" AND ca."AnalysisType"='sentiment'
            ORDER BY CASE WHEN ca."ModelVersion"='devin-swe2-dev' THEN 0 ELSE 1 END,
                     ca."AnalyzedAt" DESC
            LIMIT 1
        ) a ON true
        WHERE p."PublishedAt" >= %s AND p."ProvinceGuess" IS NOT NULL
        GROUP BY 1,2''', (since,))

    # att[prov][cid] = score ; prov_tot[prov] = soma dos scores dos candidatos
    att, prov_tot, pubs_c = {}, {}, {}
    for prov_name, ref, n_pubs, score in cur.fetchall():
        cid = cand.get((ref or "").lower())
        if not cid or not prov_name or score is None: continue
        key = prov_name.lower()
        if key not in pop: continue          # província desconhecida → ignora
        att.setdefault(key, {})[cid] = att.setdefault(key, {}).get(cid, 0.0) + float(score)
        prov_tot[key] = prov_tot.get(key, 0.0) + float(score)
        pubs_c[cid] = pubs_c.get(cid, 0) + n_pubs

    # score nacional = Σ_prov share[c,p] × peso_pop[p]
    # v0.4: províncias SEM sinal social usam o resultado oficial 2022 como prior
    # (evita que províncias sem dados "não votem" — viés de cobertura)
    cur.execute('''SELECT lower(p."Name"), c."Id", o."Percentage"
                   FROM "OfficialResults" o
                   JOIN "Elections" e ON e."Id"=o."ElectionId" AND e."Year"=2022
                   JOIN "Provinces" p ON p."Id"=o."ProvinceId"
                   JOIN "Candidates" c ON c."Id"=o."CandidateId"''')
    prior_raw = {}
    for name, cid, pct in cur.fetchall():
        prior_raw.setdefault(name, {})[cid] = prior_raw.setdefault(name, {}).get(cid, 0.0) + float(pct or 0)
    prior = {prov: {cid: s / sum(cands.values()) for cid, s in cands.items()}
             for prov, cands in prior_raw.items() if sum(cands.values()) > 0}

    scores, prov_detail, prior_used = {}, {}, []
    for prov in pop:                                   # todas as províncias com população
        w = pop[prov] / total_pop
        if prov in att:                                # há sinal social → usa atenção
            tot = prov_tot[prov] or 1.0
            for cid, s in att[prov].items():
                share = s / tot
                scores[cid] = scores.get(cid, 0.0) + share * w
                prov_detail.setdefault(cid, []).append((prov, round(share * 100, 1)))
        elif prov in prior:                            # sem sinal → prior 2022
            prior_used.append(prov)
            for cid, share in prior[prov].items():
                scores[cid] = scores.get(cid, 0.0) + share * w
    total_score = sum(scores.values()) or 1.0
    att_pct = {cid: raw / total_score * 100 for cid, raw in scores.items()}

    # ── âncora: sondagem mais recente ──────────────────────────────
    cur.execute('''SELECT s."SampleSize", s."FieldworkEnd", r."CandidateId", r."Percentage"
                   FROM "PollingSurveys" s
                   JOIN "PollingResults" r ON r."SurveyId"=s."Id"
                   WHERE s."Id" = (SELECT "Id" FROM "PollingSurveys" ORDER BY "FieldworkEnd" DESC LIMIT 1)''')
    poll_rows = cur.fetchall()
    poll_pct, w_poll, poll_info = {}, 0.0, None
    if poll_rows:
        sample, field_end = poll_rows[0][0], poll_rows[0][1]
        days_old = max(0.0, (now - field_end).total_seconds() / 86400)
        recency = 0.5 ** (days_old / 180)          # meia-vida ~180 dias
        w_poll = min(0.65, (sample / 2000.0) * recency)
        raw_sum = sum(float(r[3]) for r in poll_rows) or 1.0
        poll_pct = {r[2]: float(r[3]) / raw_sum * 100 for r in poll_rows if r[2]}
        poll_info = f"{sample} entrevistas, campo até {field_end.date()}, w={w_poll:.2f}"

    # calibração: sugestão mais recente de calibrate.py (<90 dias) sobrepõe a fórmula
    cur.execute('''SELECT "Value","Details" FROM "BacktestResults"
                   WHERE "Metric"='poll_weight_suggestion'
                     AND "Details"::jsonb->>'at' >= %s
                   ORDER BY "Id" DESC LIMIT 1''',
                ((now - timedelta(days=90)).isoformat(),))
    cal = cur.fetchone()
    if cal:
        learned = float(cal[0])
        w_poll = max(w_poll, min(0.8, learned))   # calibração só pode subir a exigência de sondagem
        poll_info = (poll_info or "sem sondagem") + f" · calibrado={learned:.2f}"

    # blend final: w_poll×sondagem + (1−w_poll)×atenção
    all_cids = set(att_pct) | set(poll_pct)
    final_pct = {cid: w_poll * poll_pct.get(cid, 0.0) + (1 - w_poll) * att_pct.get(cid, 0.0)
                 for cid in all_cids}
    fsum = sum(final_pct.values()) or 1.0
    final_pct = {cid: v / fsum * 100 for cid, v in final_pct.items()}

    # run + estimativas + cenários
    snapshot = {
        "window_days": WINDOW_DAYS, "method": "pop-weighted attention + poll anchor",
        "poll": poll_info, "poll_weight": round(w_poll, 3),
        "provinces_with_data": len(att), "provinces_prior_2022": len(prior_used),
        "population_total": total_pop,
        "limitations": "atenção≠voto; ProvinceGuess=estimativa IA; prior 2022 onde falta sinal; blend linear v0.4",
    }
    cur.execute('INSERT INTO "PredictionRuns" ("ModelId","ElectionId","RunAt","InputSnapshot") VALUES (%s,%s,%s,%s) RETURNING "Id"',
                (model_id, election_id, now.isoformat(), json.dumps(snapshot)))
    run_id = cur.fetchone()[0]

    estimates = []
    for cid, pct in sorted(final_pct.items(), key=lambda x: -x[1]):
        n_pubs = pubs_c.get(cid, 0)
        margin = max(5.0, 15.0 - min(10.0, n_pubs / 150.0))
        in_poll = "sim" if cid in poll_pct else "não"
        note = (f"{n_pubs} pubs/{len(prov_detail.get(cid, []))} prov; sondagem: {in_poll}; "
                f"w_poll={w_poll:.2f}; atenção≠voto" if n_pubs < 100
                else f"{n_pubs} publicações; calibração v0.3")
        cur.execute('''INSERT INTO "PredictionEstimates"
          ("RunId","CandidateId","ProvinceCode","PointEstimate","LowerBound","UpperBound","UncertaintyNote")
          VALUES (%s,%s,NULL,%s,%s,%s,%s)''',
          (run_id, cid, round(pct, 2), round(max(0, pct - margin), 2),
           round(min(100, pct + margin), 2), note))
        estimates.append((cid, pct, margin, n_pubs))

    ranked = sorted(estimates, key=lambda x: -x[1])
    if ranked:
        top = ranked[0][1]
        p1 = min(0.75, max(0.15, (top - 20) / 60)) if len(ranked) > 1 else 0.5
        for name, assum, prob in [
            ("Vitória no 1º turno", f"líder com {top:.0f}% estimado supera 50% efetivo", round(p1, 2)),
            ("2º turno", "dois candidatos à frente disputam a 2ª volta", round(1 - p1 - 0.15, 2)),
            ("Resultado disputado/inesperado", "abstenção, eventos ou dados insuficientes invertem", 0.15),
        ]:
            cur.execute('INSERT INTO "PredictionScenarios" ("RunId","Name","Assumptions","Probability") VALUES (%s,%s,%s,%s)',
                        (run_id, name, assum, prob))

    conn.commit()

    # saída legível
    cur.execute('SELECT "Id","FullName" FROM "Candidates"')
    id2name = dict(cur.fetchall())
    print(f"═══ PREVISÃO {election_year} — run #{run_id} ({MODEL_NAME} v{MODEL_VERSION}, {WINDOW_DAYS}d, {len(att)} provs c/ sinal + {len(prior_used)} c/ prior 2022) ═══\n")
    print(f"{'Candidato':32s} {'% estimado':>10s} {'intervalo':>18s} {'pubs':>5s}  top províncias")
    for cid, pct, margin, n_pubs in estimates:
        tops = sorted(prov_detail.get(cid, []), key=lambda x: -x[1])[:3]
        provs = ", ".join(f"{p}:{s}%" for p, s in tops)
        print(f"{id2name.get(cid,'?')[:30]:32s} {pct:9.1f}%  [{max(0,pct-margin):5.1f}–{min(100,pct+margin):5.1f}]  {n_pubs:5d}  {provs}")
    print("\nCenários:")
    cur.execute('SELECT "Name","Probability" FROM "PredictionScenarios" WHERE "RunId"=%s', (run_id,))
    for name, prob in cur.fetchall(): print(f"  {name:38s} {prob*100:.0f}%")
    print(f"\nNOTA: atenção ponderada por população + âncora de sondagem (w={w_poll:.2f}) ≠ intenção de voto.")
    print("Incerteza declarada. Províncias sem dados não contribuem; blend linear v0.3.")
    conn.close()

if __name__ == "__main__":
    main()
