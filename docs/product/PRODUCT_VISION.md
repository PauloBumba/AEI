# AEI — Visão do Produto

> Estado: **v1.4 — nova direção aprovada em 2026-12-19**. O AEI passa a ser uma plataforma de **inteligência eleitoral preditiva** para Angola 2027, sem abandonar a enciclopédia, os resultados oficiais e o acesso público.
> Documento central: [PRODUCT_MASTER.md](PRODUCT_MASTER.md).
> Especificação detalhada: [FUNCTIONAL_SPECIFICATION.md](FUNCTIONAL_SPECIFICATION.md) (v1.3).

## O que é o AEI

O **AEI — Angola Election Intelligence** é uma **plataforma de inteligência eleitoral e análise preditiva** focada nas **Eleições Gerais de Angola de 2027**. Analisa informações públicas da internet e das redes sociais para estudar e estimar cenários de resultados — com metodologia, incerteza declarada e validação histórica.

Quatro capacidades centrais:

1. **Coleta de dados** — redes sociais e plataformas públicas, notícias e portais da internet, comunicados oficiais, discursos/entrevistas/declarações, documentos de partidos e candidatos.
2. **Processamento por IA** — classificação por plataforma, identificação de candidatos/partidos, análise de temas e acontecimentos, sentimento e posicionamento, análise temporal e territorial (com evidência), deteção de tendências de atenção pública.
3. **Inteligência territorial e eleitoral** — análise por província e município, comparação entre candidatos, evolução de menções, distribuição de temas/narrativas, indicadores de atenção por plataforma.
4. **Análise preditiva** — modelos estatísticos e de machine learning, cenários e estimativas com probabilidades e intervalos de incerteza, comparação com resultados oficiais, backtesting com eleições anteriores.

A enciclopédia histórica (1992–2022), os resultados oficiais e o ciclo eleitoral 2027 continuam como parte do produto — são a base de conhecimento e a âncora de calibração das estimativas.

## Regra metodológica fundamental

> **Volume de menções, sentimento nas redes e intenção de voto não são a mesma coisa.** As estimativas são calibradas com resultados históricos e, quando disponíveis, pesquisas eleitorais representativas. A plataforma apresenta incerteza e nunca trata atividade online como representação automática do eleitorado. A localização de uma publicação não comprova a localização de quem a publicou — análise territorial exige dados confiáveis, sem atribuições inventadas.

## Dois ambientes de acesso

| Ambiente | URL | Acesso |
|---|---|---|
| **Público** (portal + Research Desk + previsões) | `/`, `/research`, `/previsoes` | **Sem cadastro, login ou conta** — limites configuráveis no Research Desk |
| **Administração** | `/admin` | **Login obrigatório** — acesso por convite, permissões e auditoria |

Não há: cadastro público, login de visitantes, área pessoal, histórico pessoal de pesquisas. Não há registo público de administradores.

## Princípios

1. Transparência e neutralidade política.
2. Acesso público às informações publicadas — **incluindo estimativas e sua incerteza**.
3. Rastreabilidade das fontes e dos modelos (`model_version` em cada sinal e previsão).
4. Precisão e validação dos dados.
5. Proteção contra manipulação e desinformação.
6. IA com referências verificáveis — e previsões com metodologia e intervalos de incerteza.
7. Privacidade dos visitantes.
8. Separação entre informação oficial, pesquisa, observação social, estimativa preditiva e análise — nunca misturadas.

## O que mudou face à v1.2

- **Removida** a proibição de previsões eleitorais (ADR 0009 reativado).
- **Redes sociais e internet passam a ser fonte primária** — coleta com classificação por plataforma, região e candidato (ADR 0003 revisto).
- **Previsões são produto**: cenários, probabilidades, intervalos de incerteza, backtesting — sempre etiquetados como estimativa do AEI, nunca como resultado oficial.
- **Mantidos**: enciclopédia, resultados oficiais, proveniência obrigatória, acesso público sem login, neutralidade editorial.
