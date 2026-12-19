# AEI — Especificação Funcional do Produto e Escopo do MVP

**Versão:** 1.1
**Estado:** Especificação funcional ajustada — aprovada como referência
**Produto:** Plataforma pública de inteligência eleitoral de Angola

---

# 1. Visão do produto

O Angola Election Intelligence (AEI) é uma plataforma pública de informação, inteligência eleitoral, pesquisa e visualização de dados sobre Angola.

Seu objetivo é reunir informações eleitorais históricas, resultados, partidos, candidatos, documentos, acontecimentos políticos, indicadores e ferramentas de pesquisa assistida por inteligência artificial.

O AEI será uma plataforma aberta. O visitante poderá consultar as informações e utilizar o Research Desk sem precisar criar uma conta.

**A única área que exigirá autenticação será a Administração.**

## 1.1 Princípios

- Transparência e neutralidade política.
- Acesso público às informações publicadas.
- Rastreabilidade das fontes.
- Precisão e validação dos dados.
- Proteção contra manipulação e desinformação.
- IA com referências verificáveis.
- Privacidade dos visitantes.
- Separação entre informação oficial, pesquisa, observação e análise.

# 2. Modelo de acesso

O AEI terá dois ambientes de acesso.

## 2.1 Ambiente público

Não exige cadastro, login, e-mail ou criação de conta.

Qualquer pessoa poderá:
- Consultar o histórico eleitoral.
- Consultar eleições e resultados.
- Consultar partidos e candidatos.
- Explorar mapas e dashboards.
- Consultar documentos públicos.
- Consultar acontecimentos.
- Consultar pesquisas e indicadores.
- Consultar fontes e metodologia.
- Utilizar o AI Research Desk, dentro dos limites estabelecidos.

Não haverá:
- Cadastro público.
- Login de visitantes.
- Área pessoal.
- Perfil de usuário público.
- Histórico pessoal de pesquisas.
- Coleções privadas.
- Favoritos associados a contas.
- Recuperação de senha para visitantes.

## 2.2 Ambiente administrativo

URL: `/admin`

Exige autenticação obrigatória.

O acesso será concedido somente a pessoas autorizadas, por convite administrativo.

Funcionalidades:
- Gestão de eleições.
- Gestão de resultados.
- Gestão de partidos.
- Gestão de candidatos.
- Gestão de documentos.
- Gestão de fontes.
- Validação e publicação.
- Gestão de usuários administrativos.
- Gestão de permissões.
- Auditoria.
- Configurações e monitoramento operacional.

Não haverá registro público de administradores.

# 3. Estrutura geral da plataforma

## 3.1 Portal público

Rotas:
- `/`
- `/historia`
- `/eleicoes`
- `/eleicoes/:id`
- `/resultados`
- `/partidos`
- `/partidos/:slug`
- `/candidatos`
- `/candidatos/:slug`
- `/acontecimentos`
- `/acontecimentos/:id`
- `/documentos`
- `/documentos/:id`
- `/geografia`
- `/pesquisas`
- `/indicadores`
- `/fontes`
- `/metodologia`
- `/sobre`
- `/research`

O portal deverá possuir navegação pública consistente, busca global, responsividade e páginas acessíveis sem autenticação.

## 3.2 AI Research Desk

Rota: `/research`

O Research Desk será público e não exigirá cadastro.

Funcionalidades:
- Perguntas em linguagem natural.
- Consulta de documentos históricos.
- Consulta aos dados eleitorais estruturados.
- Comparações históricas.
- Recuperação de fontes.
- Respostas com citações.
- Acesso aos documentos utilizados na resposta.

### Limites de utilização

A administração deverá poder configurar:
- Consultas por intervalo de tempo.
- Tamanho máximo de perguntas.
- Quantidade máxima de documentos recuperados.
- Limite de tokens ou consumo por consulta.
- Limites de concorrência.
- Proteção contra automação abusiva.
- Limites específicos por provedor de IA.

A aplicação poderá utilizar identificadores temporários de sessão e mecanismos de rate limiting para proteger os recursos, sem exigir conta.

A implementação deverá minimizar a coleta de dados pessoais e respeitar a legislação aplicável.

### Comportamento da IA

A IA deverá:
- Consultar dados estruturados quando necessário.
- Recuperar documentos relevantes.
- Apresentar referências verificáveis.
- Diferenciar fatos, fontes e interpretações.
- Informar quando não houver evidências suficientes.
- Não inventar resultados ou fontes.
- Não apresentar inferências como resultados oficiais.

## 3.3 Administração

Rotas:
- `/admin`
- `/admin/login`
- `/admin/utilizadores`
- `/admin/permissoes`
- `/admin/eleicoes`
- `/admin/resultados`
- `/admin/partidos`
- `/admin/candidatos`
- `/admin/documentos`
- `/admin/fontes`
- `/admin/geografia`
- `/admin/conectores`
- `/admin/monitoramento`
- `/admin/processamento`
- `/admin/ia`
- `/admin/rag`
- `/admin/auditoria`
- `/admin/sistema`

A administração deverá utilizar layout próprio, navegação própria e políticas de autorização no backend.

O painel deverá distinguir:
- Administrador geral.
- Operador de dados.
- Revisor de conteúdo.
- Operador técnico.

As permissões serão configuráveis. Não basta ocultar funcionalidades no frontend: toda ação administrativa deverá ser autorizada no backend.

# 4. Especificação do portal público

## 4.1 Página inicial

Rota: `/`

Apresentará:
- Identidade institucional.
- Navegação.
- Apresentação do AEI.
- Busca global.
- Visão geral do histórico eleitoral.
- Eleições disponíveis.
- Indicadores publicados.
- Mapa de Angola.
- Partidos e candidatos.
- Documentos recentes.
- Acontecimentos.
- Acesso ao Research Desk.
- Fontes e metodologia.

Os indicadores deverão utilizar dados reais e validados. Não apresentar números simulados como informação oficial.

## 4.2 História eleitoral

Rota: `/historia`

Cobertura inicial:
- 1992.
- 2008.
- 2012.
- 2017.
- 2022.

Cada período apresentará contexto, cronologia, eleições, partidos, candidatos, documentos e fontes.

A organização territorial deverá respeitar as divisões administrativas vigentes no período histórico consultado.

## 4.3 Eleições

Rotas:
- `/eleicoes`
- `/eleicoes/:id`

Lista com filtros por ano, tipo, estado de publicação e disponibilidade de dados.

A página individual apresentará:
- Identificação e contexto.
- Data e tipo.
- Partidos participantes.
- Candidatos.
- Resultados.
- Distribuição territorial.
- Documentos.
- Fontes.

## 4.4 Resultados

Rota: `/resultados`

Consultas por:
- Eleição.
- Ano.
- Partido.
- Candidato.
- Província.
- Município.
- Unidade territorial histórica.

Visualizações:
- Tabelas.
- Gráficos.
- Comparações.
- Mapas.

Todo resultado deverá possuir eleição, território, fonte, unidade, data e estado de validação.

Resultados oficiais não deverão ser misturados com pesquisas ou estimativas.

## 4.5 Partidos

Rotas:
- `/partidos`
- `/partidos/:slug`

Apresentar:
- Nome e sigla.
- Histórico documentado.
- Participações eleitorais.
- Resultados relacionados.
- Documentos.
- Fontes.

## 4.6 Candidatos

Rotas:
- `/candidatos`
- `/candidatos/:slug`

Apresentar:
- Nome.
- Histórico de candidaturas.
- Partido relacionado.
- Eleições.
- Resultados documentados.
- Biografia, somente quando sustentada por fontes.
- Documentos e referências.

## 4.7 Acontecimentos

Rotas:
- `/acontecimentos`
- `/acontecimentos/:id`

Catalogar acontecimentos políticos e eleitorais documentados, com data, descrição, categoria, pessoas ou organizações relacionadas e fontes.

## 4.8 Documentos

Rotas:
- `/documentos`
- `/documentos/:id`

Biblioteca pública com:
- Pesquisa.
- Categorias.
- Período.
- Fonte.
- Tipo.
- Metadados.
- Visualização ou acesso ao original quando permitido.

## 4.9 Geografia eleitoral

Rota: `/geografia`

Permitir:
- Mapa nacional.
- Consulta por província e município.
- Filtros por eleição.
- Comparação territorial.
- Indicadores territoriais.

As fronteiras e divisões históricas deverão ser modeladas por período de vigência.

## 4.10 Pesquisas e indicadores

Rotas:
- `/pesquisas`
- `/indicadores`

As pesquisas deverão apresentar metodologia, população, amostra, abrangência, data, margem de erro quando aplicável e limitações.

Os indicadores deverão apresentar definição, fórmula, unidade, fonte e período.

Pesquisas voluntárias não serão apresentadas como representativas da população.

## 4.11 Fontes e metodologia

Rotas:
- `/fontes`
- `/metodologia`

Apresentar origem, responsável, tipo, cobertura temporal, condições de acesso, frequência de atualização e limitações das fontes.

# 5. Dashboards públicos

O dashboard principal deverá oferecer uma visão geral do conhecimento eleitoral disponível.

Componentes:
- Histórico eleitoral.
- Indicadores gerais.
- Comparação entre eleições.
- Resultados por partido.
- Resultados por candidato.
- Resultados territoriais.
- Mapa eleitoral.
- Participação e abstenção, quando os dados estiverem disponíveis.
- Documentos e fontes relacionados.

Todos os dashboards deverão possuir filtros, informações de contexto, indicação da eleição e período e acesso à fonte dos dados.

Os dashboards não exigirão login.

# 6. Administração

## 6.1 Gestão eleitoral

- Criar e editar eleições.
- Associar partidos e candidatos.
- Importar resultados.
- Associar territórios.
- Consultar histórico de alterações.
- Validar informações.
- Publicar dados aprovados.

## 6.2 Gestão documental

- Enviar documentos.
- Registrar metadados.
- Associar fontes.
- Executar processamento.
- Revisar extrações.
- Aprovar ou rejeitar.
- Publicar ou arquivar.

## 6.3 Gestão de fontes

- Cadastrar fontes.
- Registrar URLs e referências.
- Definir categorias.
- Registrar condições de acesso.
- Definir periodicidade.
- Consultar atualizações.
- Desativar fontes.
- Registrar falhas.

## 6.4 Gestão administrativa

- Convidar administradores.
- Gerenciar contas administrativas.
- Definir permissões.
- Suspender acessos.
- Consultar auditoria.

## 6.5 Operação técnica

Evoluir para monitoramento de:
- Kafka.
- RabbitMQ.
- MassTransit.
- Redis.
- Workers.
- PostgreSQL.
- Serviços de IA.
- Processamento documental.
- Filas e falhas.
- CPU, memória e GPU.

Somente integrações efetivamente implementadas poderão ser apresentadas como operacionais.

# 7. Escopo do MVP

## 7.1 Objetivo

Entregar uma primeira versão pública confiável para consulta da história eleitoral de Angola, resultados, partidos, candidatos, documentos e dashboards, com Research Desk público.

## 7.2 Funcionalidades obrigatórias

### Portal
- Página inicial.
- História eleitoral.
- Eleições e detalhes.
- Resultados.
- Partidos e candidatos.
- Documentos.
- Fontes e metodologia.
- Busca básica.
- Geografia eleitoral disponível.

### Dashboards
- Visão geral histórica.
- Resultados por eleição.
- Indicadores documentados.
- Comparação histórica.
- Visualização territorial quando houver dados validados.

### Research Desk
- Acesso público sem cadastro.
- Limites de utilização.
- Consulta à base estruturada.
- Pesquisa documental RAG.
- Respostas com fontes e referências.
- Tratamento de ausência de evidências.

### Administração
- Login administrativo.
- Convites.
- Gestão de permissões.
- Gestão de eleições.
- Gestão de resultados.
- Gestão de partidos.
- Gestão de candidatos.
- Gestão documental.
- Gestão de fontes.
- Validação e publicação.
- Auditoria básica.

### Infraestrutura
- Backend .NET.
- Frontend React.
- Serviço de IA.
- PostgreSQL, PostGIS e pgvector.
- Armazenamento documental.
- Redis para cache quando necessário.
- Docker Compose.
- Logs e métricas.
- Testes.
- Backup e restauração.

## 7.3 Fora do MVP

- Cadastro público.
- Login de visitantes.
- Área pessoal.
- Histórico pessoal de pesquisas.
- Favoritos e coleções privadas.
- Monitoramento massivo de redes sociais.
- Análise de sentimento em escala nacional.
- Detecção avançada de bots.
- Previsões eleitorais.
- Cluster Kubernetes.
- Processamento distribuído em múltiplas máquinas.
- Pesquisas próprias com amostragem nacional.
- Relatórios automatizados avançados.

Essas funcionalidades poderão ser avaliadas nas próximas fases.

# 8. Modelo de dados funcional

Entidades de referência:

**Eleitoral**
- Election
- ElectionType
- ElectionRound
- Party
- Candidate
- Candidacy
- ElectionResult
- ResultTerritory

**Geográfico**
- Country
- Province
- Municipality
- AdministrativeUnit
- TerritoryBoundary
- TerritoryVersion

**Documental**
- Document
- DocumentVersion
- DocumentSource
- DocumentCategory
- DocumentExtraction
- DocumentValidation

**Fontes**
- Source
- SourceType
- SourceAccessPolicy
- SourceCollection
- SourceUpdateHistory

**Pesquisa**
- ResearchSession
- ResearchQuery
- ResearchAnswer
- ResearchCitation
- AnonymousUsageRecord

**Governança**
- AdminUser
- Role
- Permission
- AuditLog
- PublicationStatus
- ValidationRecord

Não haverá entidade de conta pública no MVP. Registros técnicos anônimos de utilização não devem ser confundidos com usuários cadastrados.

# 9. Requisitos de segurança

## Ambiente público
- Sem autenticação obrigatória.
- Rate limiting.
- Proteção contra abuso.
- Validação de entradas.
- Limites de consumo de IA.
- Proteção de endpoints.
- Minimização de dados pessoais.
- Sessões temporárias quando necessárias.

## Administração
- Autenticação obrigatória.
- Convites administrativos.
- Autorização por políticas.
- Gestão segura de sessões.
- Proteção contra ataques comuns.
- Auditoria das ações.
- Gestão de segredos.
- HTTPS.
- Bloqueio e revogação de acessos.

O backend deverá separar explicitamente endpoints públicos e administrativos.

# 10. Requisitos não funcionais

- Responsividade.
- Acessibilidade.
- Paginação.
- Cache de consultas públicas.
- Índices adequados.
- Observabilidade.
- Backup.
- Recuperação de falhas.
- Idempotência.
- Histórico de alterações.
- Proveniência dos dados.
- Testes automatizados.
- Proteção de dados.

# 11. Critérios de aceite do MVP

1. Qualquer pessoa consegue acessar o portal sem login.
2. Nenhuma página pública redireciona para cadastro obrigatório.
3. O Research Desk funciona sem conta.
4. O Research Desk aplica limites de utilização.
5. A administração exige autenticação.
6. Não existe cadastro público de administradores.
7. Administradores são convidados e possuem permissões.
8. As eleições disponíveis estão cadastradas.
9. Resultados publicados possuem fonte e validação.
10. Partidos e candidatos possuem páginas consultáveis.
11. Dashboards utilizam dados reais.
12. Documentos e fontes podem ser consultados publicamente quando permitidos.
13. Respostas da IA apresentam referências verificáveis.
14. As ações administrativas são auditadas.
15. Permissões são verificadas no backend.
16. Testes e restauração de backup são homologados.
17. Nenhuma informação fictícia é apresentada como fato eleitoral.

# 12. Documentação oficial

- README.md
- PROJECT_STATUS.md
- PRODUCT_VISION.md
- FUNCTIONAL_SPECIFICATION.md
- MVP_SCOPE.md
- ACCESS_CONTROL_POLICY.md
- USER_ROLES_AND_PERMISSIONS.md
- DATA_GOVERNANCE.md
- DATA_DICTIONARY.md
- ELECTION_HISTORY.md
- SOURCE_CATALOG.md
- GEOGRAPHY_STRATEGY.md
- DASHBOARD_SPECIFICATION.md
- RESEARCH_DESK_SPECIFICATION.md
- ADMINISTRATION_SPECIFICATION.md
- API_CONTRACTS.md
- ARCHITECTURE.md
- ROADMAP.md
- TESTING_STRATEGY.md

# 13. Definição final do produto

O AEI será uma plataforma de acesso público, sem cadastro ou login para visitantes.

Qualquer pessoa poderá consultar a história eleitoral de Angola, resultados, partidos, candidatos, documentos, fontes e dashboards, além de utilizar o AI Research Desk com limites de utilização.

Somente a Administração será protegida por autenticação, com acesso restrito a pessoas autorizadas.

**Prioridade do MVP: construir uma plataforma pública confiável, transparente, acessível e fundamentada em dados eleitorais verificáveis.**
