# AEI — Plano de Coleta Inicial de Conteúdo

> Como o AEI obtém as primeiras informações — **sem inventar integrações ou permissões**. Cada fonte abaixo indica tipo, estado de acesso e validação necessária.

## 1. História política e institucional

| Conteúdo | Fonte primária | Tipo | Estado |
|---|---|---|---|
| Independência, constituições, instituições | Constituição de Angola, Diário da República, portal oficial | Oficial | A verificar acesso público |
| Processo de paz, reforma institucional | Documentos oficiais + literatura académica | Oficial/Académica | Requer pesquisa manual inicial |
| História de partidos | Fundos documentais, programas, media | Secundária | Exige validação por fontes |

## 2. Biografias e figuras públicas

| Conteúdo | Fonte | Tipo | Estado |
|---|---|---|---|
| Dados biográficos de candidatos/líderes | Biografias oficiais de partidos, Diário da República, media | Mista | Cada facto com `SourceClaim` |
| Mandatos e cargos | Registos parlamentares/governamentais oficiais | Oficial | A identificar endpoints/fontes |

## 3. Eleições anteriores (1992–2022)

| Conteúdo | Fonte primária | Tipo |
|---|---|---|
| Resultados oficiais | CNE (cne.ao) — resultados por província/município | Oficial |
| Contexto de cada eleição | Literatura académica, relatórios internacionais (IFES, EISA, UE) | Secundária/Académica |
| Partidos e candidatos históricos | Registos CNE + fontes jornalísticas | Mista |

**Ação P0:** contactar/confirmar com a CNE a disponibilidade e formato dos resultados históricos detalhados.

## 4. Ciclo eleitoral 2027

| Conteúdo | Fonte | Estado |
|---|---|---|
| Calendário oficial, registo eleitoral (até 31/03/2027) | CNE — comunicados oficiais | A acompanhar |
| Material eleitoral, solução tecnológica | CNE | Já divulgado parcialmente |
| Data de votação | Ato oficial de convocação | A aguardar |
| Candidaturas, programas, debates | Partidos, CNE, media | Conforme forem publicados |

## 5. Documentos e programas

| Conteúdo | Fonte | Tipo |
|---|---|---|
| Programas eleitorais | Sites oficiais dos partidos | Institucional |
| Leis eleitorais, regulamentos | Diário da República | Oficial |
| Estudos e relatórios | Universidades, centros de investigação, organizações internacionais | Académica |

## 6. Geografia

| Conteúdo | Fonte | Estado |
|---|---|---|
| Divisões administrativas atuais | Decreto oficial / INE Angola | **A confirmar fonte oficial** |
| Limites históricos | Arquivos administrativos, literatura | Pesquisa necessária |
| Geometrias | Fontes oficiais ou geoBoundaries (apoio) | PostGIS quando disponível |

## 7. Fontes secundárias monitorizadas (pós-MVP para menções)

| Fonte | Acesso | Notas |
|---|---|---|
| CNE (cne.ao) | Público | Prioridade máxima |
| Jornais/portais angolanos | Público | News/ RSS quando disponível |
| Partidos (sites oficiais) | Público | Programas, comunicados |
| Redes sociais | APIs/restrito | Só fontes autorizadas; menções ≠ intenção de voto |

## 8. Regras do plano

1. **Nada entra sem `Source` + `SourceClaim`** — toda informação tem origem e data.
2. **Fontes oficiais primeiro** — CNE, decretos, registos parlamentares.
3. **Fontes secundárias exigem corroboração** — duas fontes independentes ou validação editorial.
4. **Sem integrações presumidas** — só APIs/fontes confirmadas como acessíveis.
5. **Cobertura visível** — o portal mostra o que está coberto e o que falta.
