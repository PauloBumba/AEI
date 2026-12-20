# AEI — História Eleitoral de Angola (estrutura e cobertura)

> **Regra:** este documento define a *estrutura* e o *estado de cobertura* — não preenche lacunas com informação inventada. Cada dado factual entrará com `Source` + `SourceClaim` + `verification_status`.
> Legenda de estados: ✅ confirmado por fonte oficial · 🟡 informação existe mas requer validação · 🔴 em disputa entre fontes · ⚪ sem dados/documentação ainda.

## 1. Mapa de cobertura

| Eleição | Ano | Tipo | Cobertura de dados | Estado geral |
|---|---|---|---|---|
| Primeiras multipartidárias | 1992 | Presidenciais e parlamento | Contexto: bem documentado; resultados detalhados por território: lacunas | 🟡 |
| Presidenciais/parlamento | 2008 | Gerais | Resultados nacionais documentados; detalhe municipal a confirmar com CNE | 🟡 |
| Presidenciais/parlamento | 2012 | Gerais | Idem | 🟡 |
| Gerais | 2017 | Gerais | Idem | 🟡 |
| Gerais | 2022 | Gerais | Idem | 🟡 |
| Ciclo em curso | 2027 | Gerais (previsto) | Registo eleitoral em atualização; data de votação por convocação oficial | 🟡 |

> **Ação P0:** confirmar com a CNE a disponibilidade e formato dos resultados históricos por província/município — determina a profundidade territorial possível.

## 2. Estrutura por eleição

Cada eleição no AEI terá uma página (`/eleicoes/:id`) com:

1. **Contexto histórico e político** — o que se passava em Angola e no mundo.
2. **Enquadramento institucional** — leis, CNE, sistema eleitoral vigente.
3. **Partidos e candidaturas** — quem concorreu, coligações, candidatos.
4. **Principais acontecimentos** — campanha, disputas, contencioso.
5. **Resultados oficiais** — nacionais e territoriais, por fonte.
6. **Cronologia** — ElectionTimelineEntry com datas e fontes.
7. **Fontes e documentos** — links para registos oficiais.
8. **Limitações e lacunas** — o que não está documentado ou está em disputa.

## 3. Notas históricas (a validar antes de publicar)

> ⚠️ As notas abaixo são **pontos de partida para pesquisa**, não dados confirmados. Cada um requer `SourceClaim` antes de aparecer no portal.

### 1992
- Primeiras eleições multipartidárias após a independência (1975) — fim do sistema de partido único.
- Principais candidatos: Eduardo dos Santos (MPLA) e Jonas Savimbi (UNITA); outras formações.
- Resultados oficiais declarados pela CNE; **amplamente contestados** — a aceitação dos resultados e a retoma da guerra civil são matéria de registo histórico em disputa entre fontes. O AEI deve apresentar as posições documentadas sem "resolver" a disputa.
- Cobertura territorial detalhada: **lacuna provável** — a granularidade municipal pode não existir em formato digital acessível.

### 2008 / 2012 / 2017 / 2022
- José Eduardo dos Santos (MPLA) venceu 2008, 2012 e 2017; João Lourenço (MPLA) venceu 2022 — **a confirmar com fonte oficial** antes de publicar.
- Sistema: presidente eleito por maioria; parlamento por representação proporcional.
- Para cada eleição: registar coligações, candidatos presidenciais, resultados nacionais e — se disponíveis — por província.

### Ciclo 2027
- Registo eleitoral em atualização até 31/03/2027; votação preferencialmente na 2ª quinzena de agosto (a confirmar por convocação).
- Acompanhar: CNE, partidos, candidatos (estados de candidatura), programas, debates.

## 4. Lacunas conhecidas a documentar

- Resultados por município de eleições antigas: disponibilidade real por confirmar.
- Biografias completas de candidatos históricos: depende de fontes.
- Dados de 1992 em formato estruturado: provavelmente exige digitalização de documentos.
- Comunas/localidades: granularidade provavelmente limitada aos resultados oficiais existentes.

## 5. Fontes a catalogar (ver SOURCE_CATALOG.md)

- CNE — resultados e registos oficiais.
- Diário da República — leis, decretos, resultados proclamados.
- Literatura académica e relatórios internacionais (IFES, EISA,União Europeia, Carter Center).
- Hemerotecas e arquivos jornalísticos.
