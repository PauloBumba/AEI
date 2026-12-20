#!/usr/bin/env bash
# AEI — benchmark de latência (baseline antes de otimizações)
# Mede: inserts em lote, inserts unitários, latência de cada endpoint
# (frio = cache miss, quente = cache hit Redis), e queries com JOIN.
#
# Uso:  ./scripts/benchmark.sh [BASE_URL] [N_REQUESTS]
# Pré-requisitos: API a correr, Postgres acessível, redis-cli disponível.

set -u
BASE="${1:-http://localhost:5000}"
N="${2:-50}"
PG="docker exec aei-postgres psql -U aei -d aei -tA"
REDIS="redis-cli"

echo "=== AEI Benchmark — baseline $(date -Is) ==="
echo "API: $BASE | requests/endpoint: $N"
echo

# ---------- 1. INSERTS ----------
echo "--- INSERTS (PostgreSQL direto) ---"

$PG -c "DELETE FROM \"SocialPublications\" WHERE \"ExternalContentId\" LIKE 'bench-%' OR \"ExternalContentId\" LIKE 'loop-%';" >/dev/null

echo -n "Insert 5.000 publicações (1 statement, generate_series): "
$PG -c "\timing on" -c "
INSERT INTO \"SocialPublications\"
  (\"PlatformId\",\"ExternalContentId\",\"ContentType\",\"CollectedAt\",\"IsDuplicate\",\"ContentHash\",\"TextContent\")
SELECT 1, 'bench-'||g, 'post', now(), false, md5('bench-'||g), repeat('x', 200)
FROM generate_series(1,5000) g;" 2>&1 | grep "Time:" | awk '{print $2" ms"}'

echo -n "Insert 1.000 publicações (loop, 1 por vez — simula ingestão real): "
START=$(date +%s%N)
$PG -c "
INSERT INTO \"SocialPublications\"
  (\"PlatformId\",\"ExternalContentId\",\"ContentType\",\"CollectedAt\",\"IsDuplicate\",\"ContentHash\")
SELECT 1, 'loop-'||g, 'post', now(), false, md5('loop-'||g) FROM generate_series(1,1000) g;" >/dev/null
END=$(date +%s%N)
echo "$(( (END-START)/1000000 )) ms total → $(( (END-START)/1000000/1000 )) µs/row (1 statement)"

echo -n "Insert unitário (1 row, mediana de 20): "
$PG -c "\timing on" -c "
INSERT INTO \"SocialPublications\" (\"PlatformId\",\"ExternalContentId\",\"ContentType\",\"CollectedAt\",\"IsDuplicate\",\"ContentHash\")
VALUES (1,'unit-'||floor(random()*1e9),'post',now(),false,md5(random()::text));" 2>&1 | grep "Time:" | head -1 | awk '{print $2" ms"}'

echo -n "SELECT count(*) SocialPublications: "
$PG -c "\timing on" -c "SELECT count(*) FROM \"SocialPublications\";" 2>&1 | grep "Time:" | awk '{print $2" ms"}'

echo
echo "--- LIMPEZA ---"
$PG -c "DELETE FROM \"SocialPublications\" WHERE \"ExternalContentId\" LIKE 'bench-%' OR \"ExternalContentId\" LIKE 'loop-%';" >/dev/null
echo "SocialPublications limpo."
echo

# ---------- 2. ENDPOINTS ----------
echo "--- ENDPOINTS (curl, $N requests cada) ---"

bench() {
  local name="$1" url="$2"
  # cold: flush da chave
  $REDIS --scan --pattern "aei:*" | xargs -r $REDIS del >/dev/null 2>&1
  local cold
  cold=$(curl -s -o /dev/null -w "%{time_total}" "$url")
  # warm: N requests
  local times=()
  for i in $(seq 1 "$N"); do
    times+=("$(curl -s -o /dev/null -w "%{time_total}" "$url")")
  done
  python3 - "$name" "$cold" "${times[@]}" <<'PY'
import sys
name, cold = sys.argv[1], float(sys.argv[2])
t = sorted(float(x) for x in sys.argv[3:])
n = len(t)
print(f"{name:38s} cold={cold*1000:7.1f}ms  min={t[0]*1000:6.1f}  avg={sum(t)/n*1000:6.1f}  p50={t[n//2]*1000:6.1f}  p95={t[int(n*0.95)]*1000:6.1f}  max={t[-1]*1000:6.1f} ms")
PY
}

bench "GET /api/status"            "$BASE/api/status"
bench "GET /health"                "$BASE/health"
bench "GET /api/provinces"         "$BASE/api/provinces"
bench "GET /api/elections"         "$BASE/api/elections"
bench "GET /api/social-platforms"  "$BASE/api/social-platforms"
bench "GET /api/elections/2022/results" "$BASE/api/elections/2022/results"
bench "GET /api/elections/2027/results" "$BASE/api/elections/2027/results"

echo
echo "--- JOINS DIRETOS (SQL que alimenta o frontend) ---"
join_bench() {
  local name="$1"; shift
  local sql="$1"
  echo -n "$name: "
  $PG -c "\timing on" -c "$sql" 2>&1 | grep "Time:" | awk '{print $2" ms"}'
}

join_bench "JOIN results+candidate+party+election (2022)" \
  "SELECT r.* FROM \"OfficialResults\" r JOIN \"Candidates\" c ON r.\"CandidateId\"=c.\"Id\" JOIN \"Parties\" p ON c.\"PartyId\"=p.\"Id\" JOIN \"Elections\" e ON r.\"ElectionId\"=e.\"Id\" WHERE e.\"Year\"=2022;"

join_bench "JOIN 21 provinces × results hipotético" \
  "SELECT p.\"Name\", count(r.*) FROM \"Provinces\" p LEFT JOIN \"OfficialResults\" r ON r.\"ProvinceId\"=p.\"Id\" GROUP BY p.\"Name\" ORDER BY p.\"Name\";"

join_bench "EXPLAIN ANALYZE results endpoint (3 includes)" \
  "EXPLAIN ANALYZE SELECT r.* FROM \"OfficialResults\" r LEFT JOIN \"Candidates\" c ON r.\"CandidateId\"=c.\"Id\" LEFT JOIN \"Parties\" p ON c.\"PartyId\"=p.\"Id\" LEFT JOIN \"Provinces\" pr ON r.\"ProvinceId\"=pr.\"Id\" WHERE r.\"ElectionId\"=5;"

echo
echo "=== fim ==="
