# Roadmap do AEI

> Estado de cada fase deve ser confirmado em `PROJECT_STATUS.md` e `docs/project-progress/`. Nada conta como feito sem evidência de execução/teste.
> Alinhado com `docs/product/MVP_SCOPE.md` (plano de 7 entregas).

## MVP — Entregas 1 a 7

### Entrega 1 — Fundação e inventário
- [ ] Inspeção do repositório / inventário do que existe (InfraControl = matéria-prima)
- [ ] Monorepo: estrutura de serviços
- [ ] Backend .NET (validar versão no ambiente)
- [ ] Frontend React + TypeScript (scaffold, layouts, navegação)
- [ ] PostgreSQL + PostGIS + pgvector; MinIO; Redis (quando necessário)
- [ ] Autenticação e permissões **somente admin** (sem login público)
- [ ] Docker Compose + observabilidade básica (logs, métricas)
- [ ] CI: build + testes

### Entrega 2 — Dados eleitorais
- [ ] Eleições históricas (1992, 2008, 2012, 2017, 2022)
- [ ] Resultados oficiais com fonte e validação
- [ ] Partidos e candidatos
- [ ] Territórios, províncias, municípios, vigência histórica
- [ ] Documentos, fontes e proveniência

### Entrega 3 — Portal público
- [ ] Todas as rotas públicas (ver FUNCTIONAL_SPECIFICATION §2)
- [ ] Busca global
- [ ] Páginas de consulta com estados vazios honestos ("em preparação")

### Entrega 4 — Dashboards
- [ ] Visão histórica, resultados por eleição, comparações
- [ ] Indicadores documentados (definição, fórmula, fonte)
- [ ] Mapa eleitoral (se dados geográficos validados)

### Entrega 5 — Research Desk
- [ ] Serviço Python + FastAPI: RAG, embeddings, recuperação
- [ ] Consultas com citações verificáveis
- [ ] Limites de uso e anti-abuso (sessão anónima)
- [ ] Tratamento de ausência de evidências

### Entrega 6 — Administração
- [ ] Gestão eleitoral, resultados, partidos, candidatos
- [ ] Gestão documental e de fontes
- [ ] Utilizadores, papéis, permissões, auditoria
- [ ] Publicação controlada (rascunho→revisão→publicado)

### Entrega 7 — Homologação
- [ ] Testes integrados, segurança, desempenho
- [ ] Backup e teste de restauração
- [ ] Publicação do MVP

## Pós-MVP (ordem indicativa)

- Área pessoal / cadastro público (se decidido retomar)
- Monitoramento de fontes públicas: conectores, Kafka, RabbitMQ/MassTransit, workers paralelos
- Análise de sentimento e temas em redes sociais
- Indicadores e pesquisas próprios
- Modelo preditivo de resultados (ver ADR 0009 — depende de dados históricos)
- Escala: Kubernetes quando justificar (ADR 0008)

## Bloqueios

| Bloqueio | Afeta |
|---|---|
| B1 pacote/repo incompleto | Entrega 1 |
| B3 NuGet/pacotes | Entrega 1 (backend .NET) |
| B5 fonte oficial de resultados (CNE) | Entrega 2 |
| B6 aprovação Meta | Pós-MVP |
| B7 consentimento/privacidade | Entrega 5 e pós-MVP |
