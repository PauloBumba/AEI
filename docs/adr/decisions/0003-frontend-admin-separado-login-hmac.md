# ADR-003: Frontend administrativo em app separada + login HMAC interino

- **Estado**: aceite
- **Data**: 2026-12-27
- **Referência**: `docs/product/FUNCTIONAL_SPECIFICATION.md` §2.2/§3.3; referência visual `InfraControl-/frontend/InfraControl.Web` (template Sakai/UniFi)

## Contexto

A spec exige (`/admin/*`, 21 rotas §3.3) um ambiente administrativo com
layout próprio, navegação própria e autorização no backend, sem registo
público. O portal público (`apps/frontend/aei-web`) é escuro, sem sidebar e
com identidade própria; a referência InfraControl é um app clara (tokens
`--uni-*`, sidebar/topbar escuros, template Sakai). Conviver os dois no
mesmo bundle significaria conflito de CSS/tema, de rota (`/admin/*` com
basename) e de ciclo de vida (o admin não é público).

Em paralelo, o novo backend Identity (`apps/backend/src`, `/api/v1/auth`)
usa **cookie** e ainda não serve os endpoints de dados que o admin lê hoje
(todos no backend legado `apps/backend/AEI.Api`, porta 5000).

## Decisão

1. **App separada** `apps/frontend/aei-admin` (Vite, porta 5174,
   `base "/admin/"` + `BrowserRouter basename="/admin"` → URLs
   `/admin/login`, `/admin/eleicoes`, …). Os estyles da referência
   (`styles.css`, `layout-sakai.css`, `prime-overrides.css`, `mobile.css`,
   `pages/login.css`, `pages/dashboard.css`) são copiados **verbatim**;
   só o conteúdo (nav, logo, texto) é do AEI.
2. **Login interino no backend legado**: `POST /api/admin/login`
   (`AdminAuthEndpoints.cs`) valida credenciais em configuração
   (`Admin__Email`/`Admin__Password`/`Admin__Secret` — só env, nunca em
   código) e emite um token **HMAC-SHA256 stateless** (12h). O frontend
   guarda o token em `localStorage` e envia `Authorization: Bearer` —
   mas a autorização real é do servidor (`IsAdminToken` para os futuros
   endpoints administrativos).
3. CORS do legado passa a aceitar `http://localhost:5174`
   (`Frontend__Origins`).
4. **Anti brute-force** (2026-12-27): o login limita tentativas por IP
   (janela fixa 5/60s por omissão, configurável) → 429 com `Retry-After`
   antes da verificação de credenciais; sucesso limpa a janela.

## Consequências

- O admin funciona hoje de ponta a ponta sem depender do backend novo.
- **Interino**: quando a nova solution (Identity cookie + controllers
  CQRS) servir os dados, o `aei-admin` passa a `POST /api/v1/auth/login`
  (cookie, `credentials: 'include'`) e o HMAC do legado é removido.
- Duas origens CORS (5173 portal, 5174 admin) enquanto os apps forem
  separados — documentado em `Frontend__Origins`.
- Perfis/roles do novo Identity (Admin/Operator/Viewer) não são duplicados
  aqui: o token interino carrega uma única role `admin` e as permissões
  finas ficam para o backend novo (§2.2: ocultar no frontend não basta).
