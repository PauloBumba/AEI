-- AEI — pgvector é OPCIONAL: requer imagem com pgvector (ex.: pgvector/pgvector ou build custom).
-- Se a extensão não existir na imagem, este script falha mas NÃO bloqueia as demais (ficheiro separado).
-- Necessário apenas quando as tabelas de embeddings/RAG forem criadas (Entrega do Research Desk).
CREATE EXTENSION IF NOT EXISTS vector;
