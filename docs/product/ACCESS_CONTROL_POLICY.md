# AEI — Política de Acesso e Permissões

> Base funcional: `FUNCTIONAL_SPECIFICATION.md` v1.2 §2–§3.3, §9.

## 0. Regra de acesso (canónica — vale para todos os documentos)

- **Não existe cadastro público.**
- **Não existe login para visitantes.**
- **Não existe perfil pessoal obrigatório.**
- **Não existe área pessoal no MVP.**
- **Nenhuma página pública pode redirecionar para login.**
- O backend permite **acesso público de leitura** às informações autorizadas/publicadas.
- **Apenas operações administrativas exigem autenticação e autorização** — acesso por convite.

Esta regra aplica-se a toda a documentação, especificações, contratos de API e implementação futura.

## 1. Dois ambientes

| Ambiente | Acesso | Notas |
|---|---|---|
| **Público** (`/`, `/research`, todas as rotas públicas) | **Sem login, sem cadastro, sem conta** | Qualquer pessoa; Research Desk com limites |
| **Administração** (`/admin`) | **Login obrigatório** | Acesso só por convite; sem registo público |

## 2. O que NÃO existe no MVP

- Cadastro público de qualquer tipo.
- Login de visitantes.
- Área pessoal, perfil público, favoritos, coleções privadas.
- Histórico pessoal de pesquisas.
- Registo público de administradores.

## 3. Papéis administrativos

| Papel | Permissões típicas |
|---|---|
| **Administrador geral** | Tudo: gestão de dados, utilizadores, permissões, configurações, publicação |
| **Operador de dados** | Importar dados, validar documentos, conferir resultados, resolver inconsistências |
| **Revisor de conteúdo** | Rever extrações e conteúdos antes de publicação |
| **Operador técnico** | Monitorar filas, workers, serviços, configuração técnica |

Permissões são **configuráveis** e verificadas **no backend** — esconder no frontend não é segurança.

## 4. Limites do Research Desk (público)

Configuráveis pela administração:

- Consultas por intervalo de tempo.
- Tamanho máximo da pergunta.
- Máximo de documentos recuperados por consulta.
- Limite de tokens/consumo por consulta e por provedor de IA.
- Limites de concorrência.
- Proteção contra automação abusiva.
- Sessão anónima com identificador temporário; `AnonymousUsageRecord` para rate limiting — **não é conta de usuário**.

## 5. Segurança

**Público:** rate limiting, proteção anti-abuso, validação de inputs, minimização de dados pessoais, sessões temporárias.

**Admin:** autenticação obrigatória, convites, autorização por políticas, gestão segura de sessões, proteção contra ataques comuns, auditoria de todas as ações, gestão de segredos, HTTPS, bloqueio/revogação de acessos.

**Separação explícita:** endpoints públicos e administrativos são separados no backend.

## 6. Auditoria

Toda ação administrativa gera `AuditLog` (ator, ação, entidade, antes/depois, timestamp) — imutável.
