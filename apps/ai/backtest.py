"""Backtest AEI — mede o erro do modelo contra resultados oficiais.

Para cada eleição que tenha PredictionRun(s) E OfficialResults:
  erro_candidato = |PointEstimate − %oficial|
  MAE  = média dos erros absolutos
  RMSE = raiz da média dos erros ao quadrado
  acc@k = % de candidatos na ordem correta (top-2)

Grava em BacktestResults (Metric='mae'|'rmse'|'acc_top2') por eleição.

Estado honesto: hoje só existe previsão para 2027 (sem resultados
oficiais ainda) → o script reporta "pendente". Quando houver dados
de ciclos passados (sondagens históricas + resultados), corre sozinho.

Uso: .venv/bin/python backtest.py
"""
import json, math, psycopg2
from datetime import datetime, timezone

PG = dict(host="localhost", port=5433, dbname="aei", user="aei", password="aei_dev_password")

def main():
    conn = psycopg2.connect(**PG); cur = conn.cursor()
    now = datetime.now(timezone.utc).isoformat()

    # eleições com previsão E resultado oficial
    cur.execute('''SELECT DISTINCT r."ElectionId", e."Year"
                   FROM "PredictionRuns" r JOIN "Elections" e ON e."Id"=r."ElectionId"
                   WHERE EXISTS (SELECT 1 FROM "OfficialResults" o WHERE o."ElectionId"=e."Id")
                   ORDER BY e."Year"''')
    targets = cur.fetchall()

    if not targets:
        cur.execute('SELECT "Year" FROM "Elections" ORDER BY "Year"')
        years = [r[0] for r in cur.fetchall()]
        print("═══ BACKTEST ═══")
        print(f"Eleições no sistema: {years}")
        print("Sem pares (previsão × resultado oficial) ainda:")
        print("  · 2027 tem previsão mas ainda não houve eleição")
        print("  · ciclos passados não têm PredictionRun (falta dados históricos de entrada)")
        print("→ backtest arranca automaticamente quando houver dados.")
        conn.close(); return

    print(f"{'Eleição':8s} {'MAE':>7s} {'RMSE':>7s} {'acc top2':>9s}  n_cand")
    for election_id, year in targets:
        # última run da eleição (+ modelo para BacktestResults.ModelId)
        cur.execute('SELECT "Id","ModelId" FROM "PredictionRuns" WHERE "ElectionId"=%s ORDER BY "Id" DESC LIMIT 1', (election_id,))
        r = cur.fetchone()
        if not r: continue
        run_id, model_id = r

        cur.execute('''SELECT c."FullName", e."PointEstimate", o."Percentage"
                       FROM "PredictionEstimates" e
                       JOIN "Candidates" c ON c."Id"=e."CandidateId"
                       FULL OUTER JOIN "OfficialResults" o
                         ON o."ElectionId"=%s AND o."CandidateId"=e."CandidateId"
                       WHERE e."RunId"=%s''', (election_id, run_id))
        rows = [(name, float(est or 0), float(act or 0)) for name, est, act in cur.fetchall()]
        if not rows: continue

        errs = [abs(est - act) for _, est, act in rows]
        mae = sum(errs) / len(errs)
        rmse = math.sqrt(sum(e * e for e in errs) / len(errs))
        # ordem: top-2 por previsão vs top-2 oficial
        pred_top2 = {n for n, _, _ in sorted(rows, key=lambda r: -r[1])[:2]}
        act_top2 = {n for n, _, a in sorted(rows, key=lambda r: -r[2])[:2]}
        acc = len(pred_top2 & act_top2) / 2

        print(f"{year:<8d} {mae:6.2f}pp {rmse:6.2f}pp {acc*100:8.0f}%  {len(rows)}")
        for metric, value in (("mae", mae), ("rmse", rmse), ("acc_top2", acc)):
            cur.execute('''INSERT INTO "BacktestResults" ("ModelId","ElectionId","Metric","Value","Details")
                           VALUES (%s,%s,%s,%s,%s)''',
                        (model_id, election_id, metric, round(value, 4),
                         json.dumps({"run_id": run_id, "n": len(rows), "at": now})))

    conn.commit()
    print("\nResultados gravados em BacktestResults.")
    conn.close()

if __name__ == "__main__":
    main()
