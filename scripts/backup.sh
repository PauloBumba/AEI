#!/usr/bin/env bash
# Backup AEI — padrão AGENTS.md: /home/bumba/backups/aei_code_*.tar.gz + aei_db_*.dump
# Uso: scripts/backup.sh   (correr no repo root; pg_dump via Docker compose)
set -euo pipefail

STAMP="$(date +%Y%m%d_%H%M%S)"
DEST="${BACKUP_DIR:-$HOME/backups}"
REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
mkdir -p "$DEST"

echo "== Backup de código: $DEST/aei_code_$STAMP.tar.gz"
# Exclui materiais não-fonte: repositórios de referência externa, dependências,
# artefactos de build e a base de dados (que tem dump próprio).
tar -czf "$DEST/aei_code_$STAMP.tar.gz" \
  -C "$REPO_ROOT" \
  --exclude='./.git' \
  --exclude='./InfraControl-' \
  --exclude='./node_modules' \
  --exclude='*/node_modules' \
  --exclude='*/bin' \
  --exclude='*/obj' \
  --exclude='./.venv' \
  --exclude='*/__pycache__' \
  --exclude='./.pytest_cache' \
  .

echo "== Backup de dados: $DEST/aei_db_$STAMP.dump"
docker compose -f "$REPO_ROOT/docker-compose.yml" exec -T postgres \
  pg_dump -U aei -Fc aei > "$DEST/aei_db_$STAMP.dump"

echo "== Verificação"
ls -lh "$DEST/aei_code_$STAMP.tar.gz" "$DEST/aei_db_$STAMP.dump"
# Integridade mínima: dump com cabeçalho PGDMP e tar legível.
head -c 5 "$DEST/aei_db_$STAMP.dump" | grep -q "PGDMP" \
  || { echo "ERRO: dump sem cabeçalho PGDMP"; exit 1; }
tar -tzf "$DEST/aei_code_$STAMP.tar.gz" > /dev/null \
  || { echo "ERRO: tar corrompido"; exit 1; }

echo "OK: backup $STAMP em $DEST"
