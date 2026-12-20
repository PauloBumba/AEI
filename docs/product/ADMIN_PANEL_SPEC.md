# AEI — Especificação do Painel de Administração

> Rota: `/admin` — **login obrigatório**, layout próprio, permissões verificadas no backend. Base: `USER_ROLES_AND_PERMISSIONS.md` + `FUNCTIONAL_SPECIFICATION.md` §6.

## 1. Dashboard administrativo (`/admin`)

Contagens **reais** (nunca simuladas):

- Eleições/ciclos cadastrados; resultados; partidos; pessoas/candidaturas.
- Documentos e fontes; pendências de validação.
- Últimas atualizações; registos por estado.
- Estado operacional dos serviços (quando integrados e testados — nunca mostrar o que não funciona).

## 2. Módulos e rotas

| Rota | Função | Papel mínimo |
|---|---|---|
| `/admin/login` | Autenticação | — |
| `/admin/utilizadores` | Listar, convidar, suspender, revogar contas admin | admin_geral |
| `/admin/permissoes` | Papéis e permissões | admin_geral |
| `/admin/eleicoes` | CRUD eleições, ciclos, rodadas, timeline | operador_dados |
| `/admin/resultados` | Importar/editar resultados (versionados) | operador_dados |
| `/admin/partidos` | CRUD partidos, coligações, ligações | operador_dados |
| `/admin/pessoas` | Pessoas, biografias, candidaturas, mandatos | operador_dados |
| `/admin/documentos` | Upload, metadados, fontes, processamento | operador_dados |
| `/admin/fontes` | Cadastro e gestão de fontes | operador_dados |
| `/admin/geografia` | Unidades territoriais, TerritoryVersion, mapeamentos | operador_dados |
| `/admin/revisao` | Fila de validação (claims, extractions, conteúdos) | revisor_conteudo |
| `/admin/publicacao` | Transições de estado (draft→review→published) | revisor_conteudo |
| `/admin/acontecimentos` | Eventos, declarações, propostas | operador_dados/revisor |
| `/admin/coleta` | Fontes, agendas de coleta, registos | operador_dados |
| `/admin/ia`, `/admin/rag` | Modelos, embeddings, reprocessamento, limites Research Desk | operador_tecnico |
| `/admin/monitoramento`, `/admin/processamento`, `/admin/sistema` | Filas, workers, erros, retries, recursos | operador_tecnico |
| `/admin/auditoria` | Consulta AuditLog | todos (leitura) |
| `/admin/configuracoes` | Configurações gerais | admin_geral |

## 3. Fluxos de aprovação (state machines)

### Conteúdo factual (claim/result/biografia)

```
draft → in_review → published
              └→ rejected → (volta a draft com notas)
```

- Quem cria (`operador_dados`) não publica — separação de funções.
- `revisor_conteudo` valida contra fontes; `published` exige `verified`.
- Toda transição gera `PublicationStatus` + `AuditLog`.

### Documentos

```
upload → processing (extração IA) → pending_review → published | archived
```

- Extração IA nunca publica sozinha — revisão humana obrigatória.

### Resultados eleitorais

```
import → pending_review → provisional_published → final_published
                                    └→ rectified (nova versão, supersedes)
```

- Provisório e definitivo são estados distintos e visíveis no público.

## 4. Regras

1. **Backend autoriza tudo** — cada endpoint `/api/admin/*` com policy; frontend só reflete.
2. **Sem dados fictícios** — o painel nunca mostra indicadores simulados como reais.
3. **Rastreabilidade** — cada registo mostra quem criou, quem validou, histórico.
4. **Módulos futuros** (Kafka, workers distribuídos) aparecem como "em breve" — nunca como operacionais sem implementação testada.
5. **Convites** — só admin geral convida; convites expirados/revogados registados.

## 5. Critérios de aceitação

- Login obrigatório; sem sessão → redirect login.
- Cada papel vê/só executa o que lhe é permitido (testado no backend).
- Fluxos de aprovação funcionam com AuditLog.
- Resultados versionados (provisório→definitivo→retificado) preservam histórico.
