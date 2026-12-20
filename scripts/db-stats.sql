-- ============================================================
-- AEI — Visão de performance da base de dados
-- Corre no Adminer (localhost:8082 → SQL command) ou:
--   docker exec -i aei-postgres psql -U aei -d aei < scripts/db-stats.sql
-- ============================================================

\echo '══════════════════════════════════════════════════════════'
\echo ' 1. QUERIES MAIS LENTAS (por tempo médio por chamada)'
\echo '══════════════════════════════════════════════════════════'
SELECT calls AS "vezes",
       round(mean_exec_time::numeric,2) AS "media_ms",
       round(max_exec_time::numeric,2)   AS "max_ms",
       round(total_exec_time::numeric,1) AS "total_ms",
       left(regexp_replace(query,'\s+',' ','g'),80) AS "query"
FROM pg_stat_statements
WHERE query NOT LIKE '%pg_stat_statements%'
  AND query NOT LIKE '%pg_catalog%'
  AND query NOT LIKE 'BEGIN%'
ORDER BY mean_exec_time DESC
LIMIT 20;

\echo ''
\echo '══════════════════════════════════════════════════════════'
\echo ' 2. QUERIES QUE MAIS TEMPO TOTAL CONSUMIRAM'
\echo '══════════════════════════════════════════════════════════'
SELECT calls AS "vezes",
       round(mean_exec_time::numeric,2) AS "media_ms",
       round(total_exec_time::numeric,1) AS "total_ms",
       left(regexp_replace(query,'\s+',' ','g'),80) AS "query"
FROM pg_stat_statements
WHERE query NOT LIKE '%pg_stat_statements%'
  AND query NOT LIKE '%pg_catalog%'
ORDER BY total_exec_time DESC
LIMIT 20;

\echo ''
\echo '══════════════════════════════════════════════════════════'
\echo ' 3. SÓ AS QUERIES DA API (tabelas de domínio)'
\echo '══════════════════════════════════════════════════════════'
SELECT calls AS "vezes",
       round(mean_exec_time::numeric,2) AS "media_ms",
       round(max_exec_time::numeric,2)   AS "max_ms",
       left(regexp_replace(query,'\s+',' ','g'),80) AS "query"
FROM pg_stat_statements
WHERE query ILIKE 'SELECT%'
  AND (query ILIKE '%Province%' OR query ILIKE '%Election%'
    OR query ILIKE '%Result%' OR query ILIKE '%Platform%'
    OR query ILIKE '%Candidate%' OR query ILIKE '%Publication%'
    OR query ILIKE '%Attention%' OR query ILIKE '%Prediction%'
    OR query ILIKE '%Person%' OR query ILIKE '%Source%')
ORDER BY mean_exec_time DESC
LIMIT 25;

\echo ''
\echo '══════════════════════════════════════════════════════════'
\echo ' 4. RESUMO GERAL'
\echo '══════════════════════════════════════════════════════════'
SELECT count(*) AS "queries_registadas",
       round(sum(total_exec_time)::numeric/1000,2) AS "tempo_total_s",
       round(avg(mean_exec_time)::numeric,2) AS "media_geral_ms"
FROM pg_stat_statements;

\echo ''
\echo '══════════════════════════════════════════════════════════'
\echo ' 5. TABELAS — tamanho e nº de linhas (onde cresce)'
\echo '══════════════════════════════════════════════════════════'
SELECT relname AS "tabela",
       n_live_tup AS "linhas",
       pg_size_pretty(pg_total_relation_size(relid)) AS "tamanho"
FROM pg_stat_user_tables
ORDER BY n_live_tup DESC
LIMIT 20;

\echo ''
\echo '══════════════════════════════════════════════════════════'
\echo ' 6. RESETAR ESTATÍSTICAS (opcional — corre 1x para limpar)'
\echo '══════════════════════════════════════════════════════════'
-- SELECT pg_stat_statements_reset();
