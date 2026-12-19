# AEI — Visão do Produto

> Estado: **definido** — especificação funcional v1.1 aprovada como referência (2026-12-19).
> Documento central do produto: [PRODUCT_MASTER.md](PRODUCT_MASTER.md).
> Especificação detalhada: [FUNCTIONAL_SPECIFICATION.md](FUNCTIONAL_SPECIFICATION.md).

## O que é o AEI

O **AEI — Angola Election Intelligence** é uma **enciclopédia histórica, política e eleitoral de Angola**, com inteligência territorial e memória pública — plataforma de informação, pesquisa e visualização de dados.

Reúne: história política e eleitoral, biografias e trajetórias documentadas, partidos, eleições e resultados, geografia política com vigência histórica, acontecimentos e memória institucional, indicadores, inteligência territorial e pesquisa assistida por IA.

**Dois ambientes de acesso:**

| Ambiente | URL | Acesso |
|---|---|---|
| **Público** (portal + Research Desk) | `/`, `/research` | **Sem cadastro, login ou conta** — limites configuráveis no Research Desk |
| **Administração** | `/admin` | **Login obrigatório** — acesso por convite, permissões e auditoria |

Não há: cadastro público, login de visitantes, área pessoal, histórico pessoal de pesquisas, coleções privadas. Não há registo público de administradores.

## Princípios

1. Transparência e neutralidade política.
2. Acesso público às informações publicadas.
3. Rastreabilidade das fontes.
4. Precisão e validação dos dados.
5. Proteção contra manipulação e desinformação.
6. IA com referências verificáveis.
7. Privacidade dos visitantes.
8. Separação entre informação oficial, pesquisa, observação e análise.

## Distinção essencial

> Uma publicação nas redes sociais **não** representa a opinião de toda a população. O AEI separa: atividade em redes, pesquisas voluntárias, pesquisas representativas e resultados oficiais. **Não transforma comentários em previsão de voto.**

Monitoramento de redes sociais, IA sobre redes e previsões eleitorais são **pós-MVP**. O MVP constrói a base de dados eleitoral confiável e o Research Desk sobre ela.
