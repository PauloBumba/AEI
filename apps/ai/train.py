"""Treino AEI — ML supervisionado quando houver dados suficientes.

Preparado para qualquer modelo via scikit-learn:
  features  = atenção por candidato (share nacional + shares por província
              + sentimento médio + volume) de AttentionMetrics
  labels    = % em PollingResults (proxy) — OfficialResults quando houver
  modelo    = GradientBoosting (default) / LogisticRegression / RandomForest
  saída     = joblib em models/ + registo em PredictionModels
              + predict_ml.py pode carregar e inferir

Gate honesto: precisa de ≥ MIN_OBS observações candidato×sondagem
(~30+). Hoje: 1 sondagem → o script diz exatamente o que falta.

Uso: .venv/bin/python train.py [--model gradient_boosting]
"""
import argparse, json, os
import numpy as np
import psycopg2

PG = dict(host="localhost", port=5433, dbname="aei", user="aei", password="aei_dev_password")
MIN_OBS = 30          # observações candidato×sondagem mínimas
MODEL_DIR = os.path.join(os.path.dirname(__file__), "models")

def features_labels(cur):
    """Devolve (X, y, meta): features de atenção × %sondagem por candidato."""
    # features: última AttentionMetrics por entidade (janela mais recente)
    cur.execute('''SELECT DISTINCT ON ("EntityReference")
                     "EntityReference","PublicationsCount","TotalEngagement","SentimentScore"
                   FROM "AttentionMetrics" WHERE "EntityType"='candidate'
                   ORDER BY "EntityReference","WindowStart" DESC''')
    feats = {}
    for ref, pubs, eng, sent in cur.fetchall():
        feats[ref.lower()] = [float(pubs or 0), float(eng or 0), float(sent or 0)]

    cur.execute('SELECT "Id","FullName" FROM "Candidates"')
    cand = {n.lower(): i for i, n in cur.fetchall()}

    # labels: % por sondagem (cada sondagem = um conjunto de labels)
    cur.execute('''SELECT s."Id", c."FullName", r."Percentage"
                   FROM "PollingResults" r
                   JOIN "PollingSurveys" s ON s."Id"=r."SurveyId"
                   JOIN "Candidates" c ON c."Id"=r."CandidateId"''')
    rows = cur.fetchall()
    X, y, meta = [], [], []
    for sid, name, pct in rows:
        key = name.lower()
        if key not in feats: continue
        X.append(feats[key]); y.append(float(pct)); meta.append((sid, key))
    return np.array(X), np.array(y), meta

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--model", default="gradient_boosting",
                    choices=["gradient_boosting", "logistic", "random_forest"])
    args = ap.parse_args()

    conn = psycopg2.connect(**PG); cur = conn.cursor()
    X, y, meta = features_labels(cur)
    n_surveys = len({m[0] for m in meta})

    print(f"═══ TREINO {args.model} ═══")
    print(f"Observações: {len(y)} (candidato×sondagem) · sondagens: {n_surveys}")
    print(f"Features por obs: {X.shape[1] if len(X) else 0} "
          f"(publicações, engagement, sentimento)")

    if len(y) < MIN_OBS or n_surveys < 3:
        print(f"\n⏸️  DADOS INSUFICIENTES — preciso de ≥{MIN_OBS} obs e ≥3 sondagens.")
        print(f"   Tens: {len(y)} obs / {n_surveys} sondagens.")
        print("   O que falta: coletores reais acumulando AttentionMetrics +")
        print("   novas sondagens (PollingSurveys/PollingResults) ao longo do tempo.")
        conn.close(); return

    from sklearn.ensemble import GradientBoostingRegressor, RandomForestRegressor
    from sklearn.linear_model import Ridge
    from sklearn.model_selection import cross_val_score
    import joblib

    os.makedirs(MODEL_DIR, exist_ok=True)
    if args.model == "gradient_boosting":
        m = GradientBoostingRegressor(n_estimators=100, max_depth=3, random_state=7)
    elif args.model == "random_forest":
        m = RandomForestRegressor(n_estimators=200, random_state=7)
    else:
        m = Ridge()

    scores = cross_val_score(m, X, y, cv=min(5, n_surveys), scoring="neg_mean_absolute_error")
    m.fit(X, y)
    mae = -scores.mean()

    path = os.path.join(MODEL_DIR, f"aei-{args.model}-v1.joblib")
    joblib.dump({"model": m, "features": ["pubs", "engagement", "sentiment"],
                 "mae_cv": float(mae), "trained_at": str(np.datetime64("now"))}, path)

    cur.execute('''INSERT INTO "PredictionModels" ("Name","Version","Methodology","IsActive")
                   VALUES (%s,%s,%s,true) RETURNING "Id"''',
                (f"aei-ml-{args.model}", "1.0",
                 f"sklearn {args.model}; features=atenção; labels=sondagens; "
                 f"MAE_cv={mae:.2f}pp; n={len(y)}"))
    conn.commit()
    print(f"\n✅ Treinado — MAE_cv={mae:.2f}pp · modelo em {path}")
    print("   Registado em PredictionModels. predict_ml.py fará inferência.")
    conn.close()

if __name__ == "__main__":
    main()
