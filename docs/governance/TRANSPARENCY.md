# AEI — Transparência e Responsabilidade Pública

> Como o AEI garante que qualquer pessoa pode verificar, questionar e confiar — ou desconfiar com informação — do que a plataforma afirma.

## 1. Princípio central

**Transparência não é um extra — é a arquitetura.** Cada decisão do AEI foi desenhada para que a verificação seja possível por terceiros, sem confiar na nossa palavra.

## 2. Os 7 pilares da transparência do AEI

### 2.1 Toda afirmação tem fonte

- Cada dado público liga-se a `Source` + `SourceClaim` + `SourceReference` (URL, documento, arquivo).
- Resultados eleitorais: fonte oficial (CNE/Diário da República) + estado de validação (`confirmed | disputed | unverified`).
- Nada é publicado sem passar por `PublicationStatus` (rascunho → revisão → publicado) — e quem publica não é quem escreveu.

### 2.2 Metodologia publicada

- Como coletamos, classificamos e agregamos está em `docs/` — público, versionado, com ADRs para cada decisão.
- O modelo preditivo tem metodologia declarada (`PredictionModel.methodology`) e parâmetros de treino registados.
- As limitações são escritas antes dos resultados — não depois de uma falha.

### 2.3 Track record público de previsões

- Toda `PredictionRun` fica registada; `BacktestResult` mede o erro contra resultados oficiais passados.
- Acertos **e falhas** são publicados — a página `/2027/previsoes` mostra o histórico do modelo.
- Uma previsão que falha não é apagada — é datada e explicada.

### 2.4 Incerteza sempre visível

- Toda estimativa tem `lower_bound` + `upper_bound` + `uncertainty_note` — nunca um número sem margem.
- Quando os dados são insuficientes, a saída é "dados insuficientes para estimar" — não um número inventado.
- Scores de IA (sentimento, confiança territorial) mostram a sua confiança — nunca são apresentados como certeza.

### 2.5 Separação de categorias — nunca misturadas

| Categoria | O que é | Nunca se apresenta como |
|---|---|---|
| Resultado oficial | Votação declarada pela autoridade | — |
| Pesquisa | Sondagem com metodologia e amostra | Resultado oficial |
| Sinal social | Menção/atenção/engajamento público | Intenção de voto |
| Análise de IA | Classificação/sentimento estimado | Facto verificado |
| Previsão AEI | Estimativa estatística com incerteza | Resultado oficial |

### 2.6 Auditoria imutável

- `AuditLog` regista toda ação administrativa: quem, o quê, quando, valor antes/depois.
- Conteúdo publicado nunca é editado destrutivamente — correções criam nova versão com histórico.
- O público pode, em princípio, solicitar a trilha de qualquer registo.

### 2.7 Independência e neutralidade

- Administração **só por convite** — sem registo público, sem comentários, sem área de membros.
- Mesma cobertura editorial para todos os partidos — regras de neutralidade em `ACCESS_CONTROL_POLICY.md`.
- Sem publicidade, sem parcerias comerciais que influenciem conteúdo (a definir formalmente na governança).
- Código aberto na medida do possível — o modelo de dados e a metodologia são públicos.

## 3. O que o AEI NÃO faz (transparência negativa)

Ser transparente inclui dizer o que **não** fazemos:

- Não fazemos sondagens próprias com amostragem (fora do MVP — declarado).
- Não vendemos dados nem perfis de utilizadores — não há contas públicas.
- Não contornamos limites de APIs ou restrições de plataformas.
- Não coletamos conteúdo privado, grupos fechados ou mensagens diretas.
- Não garantimos precisão de previsão — garantimos **método e honestidade sobre o erro**.

## 4. Correções e contestação

| Situação | Processo |
|---|---|
| Erro factual detetado | Correção com nova versão + nota de correção + AuditLog |
| Dado contestado entre fontes | Ambos os registos apresentados com fontes — sem "resolver" a disputa |
| Contestação pública | Canal de contacto público (a definir) → revisão por revisor → resposta documentada |
| Previsão falhada | Mantida no histórico com análise do erro — nunca apagada |

## 5. Transparência técnica

- **Open source gradual** — código e docs públicos no GitHub; licença a confirmar.
- **Dados abertos** — resultados e agregados públicos exportáveis (formato a definir).
- **Observabilidade** — métricas e logs operacionais acessíveis à equipa; dashboards públicos de cobertura de dados (o que coletámos, de onde, com que limitações).
- **Versionamento** — todo o conteúdo versionado; nada é sobrescrito.

## 6. Perguntas que qualquer pessoa pode fazer — e onde está a resposta

| Pergunta | Resposta em |
|---|---|
| De onde vem este número? | `SourceReference` em cada registo + `SOURCE_CATALOG.md` |
| Como mediram a atenção? | `SOCIAL_COLLECTION_SPEC.md` + `AttentionMetric` |
| Como calibraram a previsão? | `PREDICTION_SPEC.md` + `PredictionModel.methodology` |
| Qual foi o erro do modelo? | `BacktestResult` + track record público |
| Quem alterou isto? | `AuditLog` |
| O que não está coberto? | Limitações em cada spec + `PROJECT_STATUS.md` |

## 7. Compromisso

O AEI compromete-se a que **a confiança do público seja conquistada pela verificabilidade, não pedida pela autoridade**. Se uma parte do sistema não puder mostrar a sua fonte, metodologia ou incerteza — essa parte não deve ser publicada.
