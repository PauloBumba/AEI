# Roadmap do AEI

> Estado de cada fase deve ser confirmado em `PROJECT_STATUS.md` e `docs/project-progress/`. Nada conta como feito sem evidência de execução/teste.

## Fase 0 — Fundação documental ✅ (em curso)

- [x] Repositório com README, PROJECT_STATUS, CHANGELOG
- [x] Visão do produto documentada
- [ ] ADRs de arquitetura aprovados
- [ ] Modelo de dados inicial
- [ ] Fontes de dados definidas (Meta, X, TikTok, outras)

## Fase 1 — Fundação técnica

- [ ] Docker Compose com PostgreSQL, Redis, Kafka, RabbitMQ, MinIO, Ollama
- [ ] Backend .NET: solution, estrutura de projetos, health checks
- [ ] Frontend React: scaffold, layout base, autenticação
- [ ] CI: build + testes automáticos
- [ ] Deploy de desenvolvimento

## Fase 2 — Coleta e ingestão (multi-fonte)

- [ ] Interface comum `IContentSource` + primeiro conector Facebook/Meta (após aprovação B6)
- [ ] Conectores X e TikTok (estudo de viabilidade de API primeiro)
- [ ] Publicação de eventos em Kafka (`aei.content.raw`)
- [ ] Worker de ingestão: normalização, deduplicação, anonimização
- [ ] Persistência em PostgreSQL + cache em Redis
- [ ] Testes com dados reais (amostra)

## Fase 3 — Inteligência artificial

- [ ] Pipeline Python de enriquecimento
- [ ] Análise de sentimento (português de Angola)
- [ ] Classificação de tópicos e detetor de narrativas
- [ ] Scoring de menções por região/partido
- [ ] Avaliação de qualidade dos modelos

## Fase 4 — Produto

- [ ] API de consulta (agregações, séries temporais)
- [ ] Dashboard: mapa de Angola, gráficos, filtros
- [ ] Relatórios exportáveis
- [ ] Autenticação e permissões

## Fase 5 — Predição e validação

- [ ] Modelo preditivo de intenção de voto
- [ ] Calibração com resultados eleitorais oficiais (após B5)
- [ ] Publicação de previsões com intervalo de confiança
- [ ] Post-mortem após eleições reais

## Fase 6 — Escala e cobertura

- [ ] Fontes adicionais (X, TikTok)
- [ ] Observabilidade completa
- [ ] Performance e custo
- [ ] Documentação pública / open data

## Bloqueios que afetam o roadmap

| Bloqueio | Afeta fases |
|---|---|
| B4 — modelos de IA | 3, 5 |
| B5 — dados oficiais | 5 |
| B6 — aprovação Meta | 2 |
| B7 — consentimento | 2, 3 |
