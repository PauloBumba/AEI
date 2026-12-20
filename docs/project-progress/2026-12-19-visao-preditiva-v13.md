# 2026-12-19 — Mudança de visão: plataforma preditiva (v1.3)

## Decisão

O AEI passa a ser **plataforma de inteligência eleitoral e análise preditiva** para Angola 2027:
- Redes sociais/internet = fonte primária de sinais.
- IA classifica por plataforma, candidato, partido, período e região.
- Modelos estatísticos/ML estimam cenários com probabilidade e intervalo de incerteza.
- Backtesting com eleições anteriores; calibração com resultados oficiais e sondagens.
- Enciclopédia, resultados oficiais e acesso público sem login **preservados**.

## Documentos atualizados

Spec funcional v1.3 (§5E predição), PRODUCT_VISION v1.4, PRODUCT_MASTER, MVP_SCOPE (9 entregas), ELECTION_2027_SPEC, DASHBOARD_SPEC, DOMAIN_MODEL+ERD (entidades de sinais/previsão), ADR 0009 reativado, ADR 0003/0005 revistos, PLATFORM_ARCHITECTURE §6 (decisões técnicas resolvidas: .NET 10 LTS, EF Core, Identity, RabbitMQ, Redis), README.

## Regras mantidas

Menções/sentimento ≠ intenção de voto; localização só com evidência; previsão nunca = resultado oficial; incerteza sempre visível; fonte sem aprovação documentada não vai para produção.

## Próximo passo

Entrega 1 — scaffolding do monorepo (.NET 10 + React + Python + Docker Compose).
