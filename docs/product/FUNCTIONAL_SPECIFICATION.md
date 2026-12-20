# AEI — Especificação Funcional do Produto e Escopo do MVP

**Versão:** 1.3
**Estado:** Especificação funcional atualizada — nova direção preditiva aprovada em 2026-12-19
**Produto:** Plataforma pública de inteligência eleitoral preditiva, história e memória política de Angola — foco no ciclo eleitoral de 2027

---

# 1. Visão do produto

O Angola Election Intelligence (AEI) é uma plataforma pública de **inteligência eleitoral e análise preditiva** sobre Angola, com foco no ciclo eleitoral de 2027.

Seu objetivo é **analisar informações públicas da internet e das redes sociais** — combinadas com fontes oficiais, notícias, documentos e a base histórica — para estudar a opinião pública, a atenção territorial e **estimar cenários de resultados eleitorais**, sempre com metodologia, incerteza declarada e validação.

O AEI será uma plataforma aberta. O visitante poderá consultar as informações, as estimativas e utilizar o Research Desk sem precisar criar uma conta.

**A única área que exigirá autenticação será a Administração.**

## 1.2 Dimensão do produto (v1.3)

O AEI tem quatro capacidades centrais:

1. **Coleta** — redes sociais e plataformas públicas, notícias e portais da internet, comunicados oficiais, discursos/entrevistas/declarações, documentos de partidos e candidatos.
2. **Processamento por IA** — classificação por plataforma, identificação de candidatos/partidos, análise de temas e acontecimentos, sentimento e posicionamento, análise temporal e territorial (com evidência), deteção de tendências de atenção pública.
3. **Inteligência territorial e eleitoral** — análise por província e município, comparação entre candidatos, evolução de menções, distribuição de temas/narrativas, indicadores de atenção por plataforma.
4. **Análise preditiva** — modelos estatísticos e de machine learning, cenários e estimativas com probabilidades e intervalos de incerteza, comparação com resultados oficiais, backtesting com eleições anteriores.

E mantém a dimensão enciclopédica: é também uma **enciclopédia histórica, política e eleitoral de Angola** — a base de conhecimento e a âncora de calibração das estimativas.

## 1.3 As nove áreas do portal (v1.3)

1. **História de Angola** — história política, institucional e eleitoral.
2. **Pessoas e lideranças** — biografias, trajetórias, cargos e legado documentado.
3. **Partidos políticos** — história, organização, lideranças e participação eleitoral.
4. **Eleições e resultados** — eleições, candidatos, votos e evolução histórica.
5. **Geografia política** — províncias, municípios, comunas e realidade territorial.
6. **Acontecimentos e memória** — cronologia, acontecimentos, documentos e arquivos históricos.
7. **Dados e inteligência** — dashboards, indicadores, comparações e análise territorial.
8. **Previsões e sinais** — estimativas do ciclo 2027, atenção pública, cenários e incerteza.
9. **AI Research Desk** — perguntas sobre história, pessoas, eleições, documentos, dados e estimativas.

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
- `/previsoes`
- `/2027`
- `/2027/sinais`
- `/2027/previsoes`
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
- `/admin/coleta`
- `/admin/previsoes`
- `/admin/modelos`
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

# 5A. Inteligência territorial (v1.2)

## 5A.1 Navegação geográfica

Hierarquia de exploração:

```
Nível 1 — Angola (visão nacional)
Nível 2 — Província (21 províncias)
Nível 3 — Município
Nível 4 — Comuna / cidade / localidade (somente com dados geográficos confiáveis)
```

- Cidade e localidade são **entidades geográficas próprias**, não níveis administrativos equivalentes.
- Cobertura: 21 províncias, com divisão administrativa **correspondente ao período dos dados**.
- Preservar municípios/comunas/localidades mesmo sem dados eleitorais — a geografia existe independentemente dos resultados.

## 5A.2 Painel territorial

Cada território tem painel próprio com:

- Resultados eleitorais por partido e candidato.
- Comparação com eleições anteriores.
- Municípios com resultados publicados.
- Distribuição territorial dos votos.
- **Candidatos mais mencionados nas fontes monitoradas**.
- Evolução das menções públicas ao longo do tempo.
- Estimativas preditivas do território (quando o modelo cobrir o nível).

## 5A.3 Dois rankings independentes — regra fundamental

| Ranking | Base | Pergunta que responde |
|---|---|---|
| **Mais votado** | Resultados eleitorais oficiais/validados | "Quem recebeu mais votos nesta província/município?" |
| **Mais mencionado** | Menções em fontes autorizadas (notícias, YouTube, páginas públicas) | "Quem teve mais atenção pública nesta região?" |

**Nunca um ranking combinado** que misture os dois.

Regras do "mais mencionado":
- Ser o mais mencionado **não significa** ser o mais votado nem ter maior intenção de voto.
- Localização só com **evidência própria** — uma menção não atribui a pessoa a Luanda/Benguela por inferência. Sem evidência → `localização desconhecida`.
- Indicador de **atenção pública**, não de intenção de voto.

## 5A.4 Filtros dos painéis

Filtros partilhados e encadeados: província → município (atualiza automaticamente) → eleição/período → tipo de análise:

- Resultados e candidatos mais votados
- Candidatos mais mencionados
- Desempenho dos partidos
- Comparação histórica

## 5A.5 Painéis específicos

| Painel | Conteúdo |
|---|---|
| Nacional | Angola inteira, comparação entre províncias |
| Provincial | Indicadores e resultados da província |
| Municipal | Resultados e indicadores do município |
| Comunal/local | Dados detalhados quando disponíveis |
| Candidatos | Desempenho eleitoral + presença em fontes |
| Partidos | Votos, evolução, distribuição territorial |
| Histórico | Comparação entre eleições |
| Atenção pública | Menções, assuntos, evolução de visibilidade por plataforma/região |
| Previsões | Estimativas do ciclo 2027 com probabilidade e intervalo de incerteza |

Todos partilham filtros de período, eleição, território, partido e candidato.

## 5A.6 Regras anti-enviesamento (obrigatórias)

1. **Não inventar resultados** — sem dados num município, mostrar "sem dados disponíveis".
2. **Ausência de dados ≠ zero votos** — situações diferentes, exibir diferente.
3. **Não misturar eleições** — cada resultado pertence a eleição, data e unidade territorial específicas.
4. **Preservar geografia histórica** — limites mudam; registar divisão válida por período; nunca associar resultado de 2008 a divisão atual sem correspondência documentada.
5. **Identificar a fonte** — todo indicador permite consultar a origem.
6. **Mostrar cobertura** — quantos municípios têm dados e quantos não.
7. **Não generalizar redes sociais** — menções não representam a população.
8. **Não inferir localização** — desconhecida fica desconhecida.
9. **Não comparar indicadores incompatíveis** — votos absolutos, percentuais, menções e engajamento são medidas diferentes.
10. **Exibir metodologia e limitações** — o visitante sabe como cada indicador foi calculado.

## 5A.7 Módulo técnico: Geografia e Inteligência Territorial

- Cadastro hierárquico: províncias → municípios → comunas → cidades/localidades.
- Histórico de divisões e alterações administrativas (`TerritoryVersion`).
- Identificadores geográficos estáveis + PostGIS para limites e mapas.
- Resultados associados ao território da época — não à divisão atual.
- Menções associadas a território **somente quando localização verificável**.
- Filtros geográficos reutilizáveis em todos os painéis.
- Indicadores de qualidade e cobertura dos dados.

# 5B. Perfis de pessoas e partidos (v1.2)

## 5B.1 Perfil de candidato

Cada candidato tem página própria — ficha biográfica e histórica:

- **Identificação**: nome completo e público.
- **Informações biográficas** (só documentadas): nascimento, formação, profissão, trajetória profissional e política, cargos públicos, mandatos.
- **Trajetória eleitoral**: eleições, partido/coligação, resultados, distribuição territorial, comparação histórica.
- **História e legado**: acontecimentos relacionados, iniciativas documentadas, controvérsias **atribuídas às respetivas fontes**, interpretações históricas identificadas por autor.
- **Fontes e referências** em tudo.

**Proibido:** biografia inventada por IA; informações pessoais sem fonte.

## 5B.2 História política de Angola

Linha do tempo histórica (não só eleições):

- Independência e formação do Estado.
- Contexto político e institucional; evolução do sistema político.
- Constituição e mudanças institucionais.
- História dos partidos e movimentos políticos.
- Acontecimentos que influenciaram a política.
- Processo de paz e transformação institucional.
- Evolução do sistema eleitoral.
- Eleições e resultados (1992, 2008, 2012, 2017, 2022 com capítulos próprios: contexto, acontecimentos, candidatos, partidos, resultados, consequências).
- Participação política e cidadania.

## 5B.3 Página de partido

- Nome completo e sigla; fundação e contexto; fundadores (quando documentados).
- Evolução histórica; ideologia **declarada pelo partido e por fontes identificadas**.
- Lideranças ao longo do tempo; participação em eleições; resultados.
- Representação institucional; programas e manifestos.
- Documentos, discursos e acontecimentos associados.

Objetivo: conhecer a trajetória do partido sem depender só de material produzido por ele.

## 5B.4 Geografia política local

Em cada território: história política local documentada, candidatos relacionados, resultados por eleição, partidos e participação, representantes e cargos públicos documentados, acontecimentos, documentos e fontes locais, indicadores de atenção pública (com metodologia e limitações).

# 5C. Conectividade entre entidades (v1.2)

As informações **não podem ficar isoladas**. Regras de navegação cruzada:

- **De um candidato** deve ser possível chegar a: partido, eleições, resultados, territórios dos resultados, acontecimentos da trajetória, documentos/discursos.
- **De uma eleição**: candidatos, partidos, territórios, documentos e acontecimentos do período.
- **De um território**: história local, candidatos, partidos, representantes, acontecimentos, documentos.
- **De um acontecimento**: entidades, pessoas, partidos e documentos relacionados.
- Tudo converge para o **Research Desk** para investigação.

# 5D. Memória Política e Institucional de Angola (v1.2)

Camada de memória pública que reúne:

- Biografias documentadas.
- Arquivos históricos.
- Discursos e entrevistas.
- Programas políticos.
- Documentos oficiais.
- Fotografias históricas **com identificação de origem**.
- Cronologias e registos de mandatos.
- Acontecimentos relevantes.
- Referências bibliográficas e fontes jornalísticas.

**Regra:** o "legado" não é um selo de aprovação do AEI — é uma coleção de factos, iniciativas, decisões, documentos e interpretações identificadas, permitindo que o visitante compreenda diferentes perspetivas.

# 5E. Análise preditiva e sinais públicos (v1.3)

> O AEI estima cenários de resultados do ciclo 2027 a partir de sinais públicos — **sempre como estimativa do AEI, nunca como resultado oficial**. Metodologia completa em `docs/adr/0009-modelo-preditivo.md`.

## 5E.1 Fontes de sinais

- **Redes sociais e plataformas públicas** — publicações, menções, partilhas, comentários (conforme APIs e termos de cada plataforma).
- **Notícias e portais da internet** — cobertura mediática, temas, enquadramento.
- **Fontes oficiais e documentos** — comunicados, debates, programas (contexto e âncora).

Filtros obrigatórios por: **plataforma, candidato, partido, período e região** (região só com evidência territorial).

## 5E.2 Sinais calculados

Por entidade × território × período:

- Volume de menções (deduplicado).
- Sentimento líquido (positivas − negativas).
- Alcance/engagement (partilhas, reações — proxy de intensidade).
- Temas e narrativas dominantes.
- Velocidade de propagação (momentum).
- Distribuição territorial das menções (só com evidência).

Cada sinal regista `model_version`, fonte e período.

## 5E.3 Estimativas e cenários

- **Estimativa pontual + intervalo de confiança** por candidato/partido (e território quando o modelo cobrir).
- **Cenários** (ex.: base, otimista, pessimista) com probabilidades.
- **Comparação com resultados oficiais** quando existirem.
- **Backtesting** com eleições anteriores — limitações de dados históricos declaradas.

## 5E.4 Regras de apresentação (obrigatórias)

1. Toda previsão exibe **metodologia, data do modelo, intervalo de incerteza e fontes**.
2. Previsão **nunca** é apresentada como resultado oficial nem como certeza.
3. Menções/sentimento **nunca** são convertidos diretamente em intenção de voto sem calibração documentada.
4. Incerteza alta é mostrada como incerteza — "dados insuficientes" é um resultado válido.
5. Histórico de **acertos e falhas** das estimativas é público.
6. Localização de publicação **não** implica localização do autor — sem evidência, território = desconhecido.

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

## 6.3A Gestão de coleta e sinais

- Cadastrar conectores de coleta (plataformas, notícias, RSS, APIs oficiais).
- Definir termos de acesso e aprovações por fonte (`terms_reviewed`, `approval_status`).
- Monitorar recolhas: volume, erros, falhas, cobertura por plataforma/região.
- Consultar publicações recolhidas e sua classificação (entidade, tema, sentimento).
- Gerir reprocessamento por `model_version`.

## 6.3B Gestão de previsões e modelos

- Cadastrar `PredictionModel` (versão, tipo, parâmetros, período de treino).
- Executar/gerar `PredictionRun` (previsão datada, com intervalos de incerteza).
- Publicar/retirar estimativas — sempre com metodologia e incerteza.
- Registar `BacktestResult` (comparação com resultados oficiais).
- Consultar histórico de acertos/falhas.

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
- Cluster Kubernetes.
- Processamento distribuído em múltiplas máquinas.
- Pesquisas próprias com amostragem nacional.
- Relatórios automatizados avançados.
- Detecção de bots em escala (avaliação posterior — ver ADR 0009 riscos).

> **Nota v1.3:** a coleta de redes sociais, a análise de sinais e as **estimativas preditivas passam a fazer parte do produto** (ver §5E). A profundidade depende da disponibilidade de APIs e aprovações — mas a arquitetura e o modelo de dados já as preveem desde a Entrega 1. O que permanece fora: Kubernetes, cluster, amostragem própria.

> **Nota v1.2:** a dimensão enciclopédica (biografias, história política, páginas de partido detalhadas, inteligência territorial completa) expande o produto. O MVP mantém o núcleo confiável; a profundidade enciclopédica entra por fases — ver `MVP_SCOPE.md`.

# 8. Modelo de dados funcional

Entidades de referência:

**Eleitoral**
- Election
- ElectionType
- ElectionRound
- Party
- Candidate
- Person (pessoa pública — candidato, líder, figura histórica)
- Candidacy
- Mandate / PublicOffice (cargos e mandatos)
- ElectionResult
- ResultTerritory
- HistoricalEvent (acontecimentos com data, categoria, entidades relacionadas)
- BiographySection / TimelineEntry (secções biográficas e cronologias, cada uma com fonte e verificação)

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

**Menções/sinais públicos** (v1.3)
- SocialPlatform (Facebook, X, TikTok, YouTube, notícias, web)
- SocialPublication (publicação coletada: texto, url, data, plataforma, métricas públicas)
- PublicationEntityLink (publicação ↔ Person/Party/Topic — classificação IA)
- ContentAnalysis (sentimento, temas, posicionamento — com `model_version`)
- AttentionMetric (agregado: menções/sentimento/alcance por entidade×território×período)
- MentionTerritoryLink (território só com evidência)

**Preditivo** (v1.3)
- PredictionModel (versão, tipo, parâmetros, treino)
- PredictionRun (estimativa datada por entidade/território)
- PredictionEstimate (valor + intervalo de confiança + probabilidade)
- PredictionScenario (cenários base/otimista/pessimista)
- BacktestResult (comparação estimativa vs. resultado oficial)
- PollingSurvey (pesquisas públicas — âncora de calibração, com metodologia)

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
17. Nenhuma informação fictícia é apresentada como facto eleitoral.
18. Estimativas preditivas (quando existirem) exibem metodologia, incerteza e data do modelo — nunca apresentadas como resultado oficial.
19. Sinais públicos (menções, sentimento, alcance) são filtráveis por plataforma, candidato, partido, período e região — região só com evidência.
20. Toda coleta regista fonte, termos de acesso e estado de aprovação.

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

O AEI será uma plataforma pública de **inteligência eleitoral e análise preditiva** para Angola — com foco no ciclo eleitoral de 2027 — sem cadastro ou login para visitantes.

Qualquer pessoa poderá consultar a história eleitoral de Angola, resultados, partidos, candidatos, documentos, fontes e dashboards; explorar os **sinais de atenção pública** (menções, sentimento, alcance por plataforma/região); consultar as **estimativas preditivas** com metodologia e incerteza; e utilizar o AI Research Desk com limites de utilização.

Somente a Administração será protegida por autenticação, com acesso restrito a pessoas autorizadas.

**Prioridade do MVP: construir uma plataforma pública confiável, transparente e acessível — assente em dados verificáveis e capaz de estimar cenários eleitorais com incerteza declarada.**
