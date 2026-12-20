# 2026-12-19 — Entrega 2: dados eleitorais + ingestão social estruturada

## Feito

- Modelo de domínio .NET (19 entidades) alinhado com DOMAIN_MODEL.md §9, com índices de deduplicação (`PlatformId+ExternalContentId` único, `ContentHash`).
- Seed: 21 províncias conforme Lei n.º 14/24 (vigente 01/01/2025 — Cubango e Cuando substituem Cuando-Cubango; Icolo e Bengo e Moxico-Leste são novas), eleições 1992–2027, 4 plataformas sociais.
- Endpoints públicos de leitura para províncias, eleições, resultados e plataformas.
- Módulo Python `aei_collectors`: coletores independentes por plataforma, normalização para `SocialContent`, catálogo de monitorização, eventos Kafka versionados, scheduler de coleta contínua fora da API, dedup e métricas.
- 8 testes novos; `pytest` total: 11 passed.

## Não feito / pendente

- `dotnet build` da Entrega 2 não verificado (interrompido).
- Runtime Docker por verificar (B8).
- Resultados oficiais 1992–2022 sem fonte confirmada (B5/CNE).
- Credenciais de API das 4 plataformas ausentes — **nenhuma coleta real executada**; TikTok tem acesso restrito a parceiros.
- Sede da província de Cubango por confirmar (B9).

## Decisões

- Conectores sociais implementados agora mas **ativação formal na Entrega 7** (roadmap do utilizador).
- Índice de atenção ≠ intenção de voto; calibração do modelo na Entrega 8 com dados históricos + backtesting.
