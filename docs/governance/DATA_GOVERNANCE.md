# AEI — Governança e Proveniência de Dados

> Política de como cada informação é armazenada, verificada e corrigida.

## 1. Proveniência obrigatória

Toda informação factual no AEI liga-se a:

| Campo | Função |
|---|---|
| `Source` | Origem identificada (CNE, partido, órgão oficial, media, arquivo) |
| `SourceClaim` | A afirmação específica atribuída à fonte |
| `published_at` | Data de publicação original |
| `collected_at` | Data de recolha pelo AEI |
| `collector`/`responsible` | Quem inseriu/validou |
| `verification_status` | Estado de verificação |
| `AuditLog` | Histórico de alterações |

## 2. Estados de verificação

```
unverified → pending_review → verified → (disputed → re-verified) → archived
```

- `unverified`: entrou no sistema, ainda não revista.
- `pending_review`: em fila de revisão.
- `verified`: confirmada por revisor humano.
- `disputed`: fontes divergem — registada a divergência, não escondida.
- `rejected`/`archived`: não publicada / retirada.

## 3. Divergências entre fontes

Quando duas fontes divergem (ex.: datas, resultados, cargos):

1. Ambas as `SourceClaim` são mantidas.
2. O registo fica `disputed` com as posições documentadas.
3. A UI mostra a divergência — o AEI não "escolhe" silenciosamente.
4. Resolução exige decisão editorial documentada.

## 4. Correções sem perda de histórico

- **Nunca UPDATE destrutivo** de conteúdo validado: correções criam nova versão ou novo claim.
- `ElectoralResult` usa versionamento (`provisional → final → rectified` com `supersedes`).
- `Document` tem `DocumentVersion` imutável.
- `AuditLog` regista quem mudou o quê e quando.

## 5. Regras para a IA

- A IA **extrai e propõe** — nunca publica.
- Toda saída de IA (`DocumentExtraction`, `ResearchAnswer`) passa por validação humana antes de virar facto.
- `ResearchCitation` só referencia registos existentes — sem evidência, a IA declara "informação insuficiente".
- Respostas de IA são identificadas como tal — nunca presented como fonte oficial.

## 6. Dados pessoais

- Biografias só incluem dados públicos e documentados.
- Sem login público → sem recolha de dados pessoais de visitantes.
- `AnonymousUsageRecord` usa hashes — não perfis.

## 7. Classificação de fontes

| Tipo | Exemplos | Peso |
|---|---|---|
| **Primária oficial** | CNE, decretos, resultados oficiais, atas | Máximo |
| **Institucional** | Sites de partidos, programas oficiais | Alto (com contexto) |
| **Secundária jornalística** | Media angolana e internacional | Médio |
| **Académica** | Estudos, relatórios | Médio/alto |
| **Secundária não validada** | Blogs, agregadores | Baixo — exige corroboração |
