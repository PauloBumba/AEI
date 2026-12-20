"""Calibração AEI — ajusta o peso da sondagem no blend do predict.py.

Ideia (sem circularidade):
  A sondagem é o proxy de verdade. Recuperamos a componente "atenção"
  do último run (final = w·poll + (1−w)·att  ⇒  att = (final − w·poll)/(1−w))
  e medimos MAE(atenção, sondagem).

  · atenção ≈ sondagem → atenção é bom proxy → poll_weight BAIXO
  · atenção ≠ sondagem → atenção não é fiável → poll_weight ALTO

  w_sugerido = clamp(0.4 + MAE/25, 0.4, 0.8)   (heurística documentada)

Grava BacktestResults Metric='poll_weight_suggestion'; predict.py lê
a sugestão mais recente (<90 dias) e usa-a como w_poll.

Uso: .venv/bin/python calibrate.py
"""
import json, psycopg2
from datetime import datetime, timezone

PG = dict(host="localhost", port=5433, dbname="aei", user="aei", password="aei_dev_password")

def main():
    conn = psycopg2.connect(**PG); cur = conn.cursor()
    now = datetime.now(timezone.utc)

    # último run com estimativas
    cur.execute('''SELECT r."Id", r."ModelId", r."ElectionId", r."InputSnapshot"
                   FROM "PredictionRuns" r ORDER BY r."Id" DESC LIMIT 1''')
    run = cur.fetchone()
    if not run:
        print("Sem PredictionRuns — corre predict.py primeiro."); return
    run_id, model_id, election_id, snap_raw = run
    snap = json.loads(snap_raw) if snap_raw else {}
    w0 = float(snap.get("poll_weight") or 0.0)

    # estimativas do run
    cur.execute('''SELECT "CandidateId","PointEstimate" FROM "PredictionEstimates" WHERE "RunId"=%s''', (run_id,))
    final = {cid: float(p) for cid, p in cur.fetchall()}

    # sondagem mais recente
    cur.execute('''SELECT s."Id", r."CandidateId", r."Percentage"
                   FROM "PollingSurveys" s JOIN "PollingResults" r ON r."SurveyId"=s."Id"
                   WHERE s."Id"=(SELECT "Id" FROM "PollingSurveys" ORDER BY "FieldworkEnd" DESC LIMIT 1)''')
    poll_rows = cur.fetchall()
    if not poll_rows:
        print("Sem sondagens — nada para calibrar."); return
    survey_id = poll_rows[0][0]
    poll_raw = {cid: float(p) for _, cid, p in poll_rows}
    psum = sum(poll_raw.values()) or 1.0
    poll = {cid: v / psum * 100 for cid, v in poll_raw.items()}

    # recupera atenção: att = (final − w0·poll)/(1−w0)
    att = {}
    if w0 < 0.999:
        for cid in set(final) | set(poll):
            att[cid] = (final.get(cid, 0.0) - w0 * poll.get(cid, 0.0)) / (1 - w0)
    else:
        print("w_poll≈1 — atenção não recuperável, calibração impossível."); return

    cids = set(att) | set(poll)
    errs = [abs(att.get(c, 0) - poll.get(c, 0)) for c in cids]
    mae = sum(errs) / len(errs) if errs else 0.0
    w_sugg = min(0.8, max(0.4, 0.4 + mae / 25.0))

    details = json.dumps({
        "run_id": run_id, "survey_id": survey_id, "w_used": round(w0, 3),
        "mae_attention_vs_poll": round(mae, 2), "n_candidates": len(cids),
        "at": now.isoformat(),
    })
    cur.execute('''INSERT INTO "BacktestResults" ("ModelId","ElectionId","Metric","Value","Details")
                   VALUES (%s,%s,'poll_weight_suggestion',%s,%s)''',
                (model_id, election_id, round(w_sugg, 4), details))
    cur.execute('''INSERT INTO "BacktestResults" ("ModelId","ElectionId","Metric","Value","Details")
                   VALUES (%s,%s,'attention_poll_mae',%s,%s)''',
                (model_id, election_id, round(mae, 4), details))
    conn.commit()

    print(f"═══ CALIBRAÇÃO ═══")
    print(f"Run #{run_id} (w usado: {w0:.2f}) × sondagem #{survey_id}")
    print(f"MAE atenção×sondagem: {mae:.2f}pp em {len(cids)} candidatos")
    print(f"w_poll sugerido: {w_sugg:.2f}  (0.4=confia na atenção · 0.8=sondagem domina)")
    print(f"Gravado em BacktestResults → predict.py usa nas próximas runs.")
    conn.close()

if __name__ == "__main__":
    main()
