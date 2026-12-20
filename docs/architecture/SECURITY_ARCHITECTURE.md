# AEI — Arquitetura de Segurança

> Acesso, autenticação, proteção de dados e conformidade. Complementa `ACCESS_CONTROL_POLICY.md`, `USER_ROLES_AND_PERMISSIONS.md`, ADR 0007.

## 1. Modelo de acesso (regra canónica)

- **Portal público + Research Desk:** sem login, sem conta, sem área pessoal.
- **Administração (`/admin`):** login obrigatório, acesso por convite, permissões por papel, auditoria.
- **Backend:** leitura pública de registos `published`; escrita só admin autenticado + autorizado.

## 2. Autenticação e autorização

- **ASP.NET Core Identity** para contas admin — sem JWT caseiro.
- Convites por token único com expiração; último admin geral não pode ser suspenso.
- RBAC: admin geral, operador de dados, revisor, operador técnico — permissões no backend, não só no frontend.
- Políticas de autorização por endpoint/ação.

## 3. Proteção de dados e privacidade

- **Visitantes:** sessão anónima no Research Desk; rate limiting; sem tracking de dados pessoais; minimização.
- **Fontes públicas:** apenas dados públicos; anonimização de autores onde aplicável.
- **Segredos:** fora do código (env/secret manager); rotação; nunca commitados.
- **Uploads:** validação de tipo/tamanho; scan quando aplicável; MinIO com URLs assinadas.

## 4. Proteção de endpoints

- Rate limiting público (Research Desk, APIs de leitura).
- Validação de entradas (anti-injection, XSS, SSRF em conectores).
- HTTPS em produção; headers de segurança.
- Circuit breaker + timeouts em chamadas externas.

## 5. Segurança da plataforma distribuída

- Filas/brokers: autenticação e TLS entre serviços; DLQ isolada.
- Workers: menor privilégio; credenciais por serviço.
- Observabilidade não expõe dados sensíveis em logs/métricas.
- Auditoria imutável de ações admin (`AuditLog`).

## 6. Conformidade e ética

- Coleta respeita APIs, termos e aprovações (`terms_reviewed`, `approval_status` por fonte).
- Consentimento/privacidade de dados pessoais: bloqueio aberto (B7) — avaliar antes de dados de autor identificáveis.
- Neutralidade editorial e anti-desinformação: ver `DATA_GOVERNANCE.md`, ADR 0007.
- IA: citações só de registos existentes; previsões com incerteza — nunca fatos inventados.

## 7. Riscos residuais (declarar)

- Aprovações de API de plataformas (Meta, X, etc.) — dependência externa.
- Viés de cobertura das redes vs. eleitorado — limitação metodológica publicada.
- Bots/astroturfing — detetor é fase posterior.
