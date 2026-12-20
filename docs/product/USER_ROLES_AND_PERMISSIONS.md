# AEI — Papéis e Permissões de Utilizadores

> **Escopo: exclusivamente utilizadores administrativos.** Não existem contas públicas, visitantes registados ou área pessoal — ver a regra canónica em `ACCESS_CONTROL_POLICY.md` §0.
>
> Base: `ACCESS_CONTROL_POLICY.md` + `FUNCTIONAL_SPECIFICATION.md` v1.2 §3.3/§9. **Não existem contas públicas** — só utilizadores administrativos.

## 1. Autenticação administrativa

- Login em `/admin/login` — credenciais emitidas **somente por convite**.
- JWT com expiração curta + refresh token; sessões revogáveis.
- Sem registo público, sem "esqueci a senha" self-service — recuperação via admin geral.
- Proteção: rate limiting no login, bloqueio após tentativas falhadas, HTTPS obrigatório.

## 2. Sistema de convites

```
Admin geral → cria convite (email + papel proposto + expiração)
→ convidado recebe link único → define password → conta ativa
→ AuditLog regista criação, aceitação e primeiro acesso
```

- Convite é único, expirável (ex.: 72h) e de uso único.
- Só `admin_geral` convida outros `admin_geral`; outros papéis não gerem utilizadores.
- Convites pendentes visíveis na gestão de utilizadores; podem ser revogados.

## 3. RBAC — papéis e permissões

| Permissão | Admin geral | Operador dados | Revisor conteúdo | Operador técnico |
|---|---|---|---|---|
| Gestão de eleições/ciclos | ✅ | ✅ | — | — |
| Importar resultados | ✅ | ✅ | — | — |
| Editar partidos/pessoas/candidaturas | ✅ | ✅ | — | — |
| Upload e metadados de documentos | ✅ | ✅ | — | — |
| Revisar/validar conteúdo (fila) | ✅ | — | ✅ | — |
| Publicar conteúdo aprovado | ✅ | — | ✅ | — |
| Rejeitar conteúdo | ✅ | — | ✅ | — |
| Gestão de fontes | ✅ | ✅ | — | — |
| Gestão geográfica | ✅ | ✅ | — | — |
| Gestão de utilizadores/convites | ✅ | — | — | — |
| Definir papéis/permissões | ✅ | — | — | — |
| Auditoria (consulta) | ✅ | ✅ leitura | ✅ leitura | ✅ leitura |
| Configuração técnica/sistema | ✅ | — | — | ✅ |
| Monitorização operacional (filas, workers) | ✅ | — | — | ✅ |
| Gestão de modelos de IA / RAG | ✅ | — | — | ✅ |

Regras:
- Permissões são **configuráveis** (tabela `Role`/`Permission`), não hardcoded.
- Backend verifica policy em **cada** endpoint admin — frontend só esconde UI.
- Princípio do menor privilégio: operador técnico não edita conteúdo; revisor não gere utilizadores.

## 4. Gestão de utilizadores e ciclo de vida

- Estados da conta: `invited → active → suspended → revoked`.
- `suspended`: acesso bloqueado, dados preservados, AuditLog regista.
- `revoked`: acesso removido definitivamente.
- Sem auto-registo; último `admin_geral` ativo não pode ser suspago (guarda de segurança).

## 5. Auditoria

- Toda ação admin gera `AuditLog`: ator, ação, entidade, valores antes/depois, timestamp, IP.
- Consultável por admin geral e (leitura) pelos outros papéis.
- Auditoria é imutável — nem admin geral apaga registos.

## 6. Proteção de rotas e operações

- Frontend: rotas `/admin/*` exigem sessão válida; sem sessão → `/admin/login`.
- Backend: `[Authorize(Policy="...")]` por grupo de endpoints; `publication` exige papel com permissão de publicar.
- Endpoints públicos (`/api/public/*`) **nunca** expõem conteúdo não publicado nem dados de admin.

## 7. Recuperação e revogação

- Perda de password: admin geral redefine e invalida sessões.
- Suspeita de comprometimento: suspender conta + revogar sessões + rever AuditLog.
- Saída de elemento da equipa: `revoked` + preservação do histórico de auditoria.
