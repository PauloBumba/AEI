# AEI — Especificação de Coleta e Sinais (Entrega 7)

> Escopo: ingestão de redes sociais e fontes públicas como **fonte primária de sinais**, monitoramento de atores/temas, normalização e publicação de eventos. **Não inclui** o modelo preditivo (Entrega 8) nem o Research Desk (Entrega 5).
> Regra de honestidade: nenhuma plataforma é declarada integrada sem credenciais e permissões reais; o que depende de aprovação externa é marcado como tal.

## 1. Plataformas e estado de acesso

| Plataforma | API oficial | Acesso necessário | Estado |
|---|---|---|---|
| Facebook | Meta Graph API | App Meta + access token + permissões de página | 🟡 requer aprovação (B6) |
| YouTube | YouTube Data API v3 | Google Cloud API key + quotas | 🟡 requer credencial |
| X (Twitter) | X API v2 | Bearer token (planos pagos para volume útil) | 🟡 requer credencial |
| TikTok | Research/Display API | Acesso restrito a parceiros aprovados | 🔴 muito restrito |

**Nenhuma plataforma está integrada.** A estrutura de coletores existe; a coleta real depende de credenciais e aprovações — documentado em `PROJECT_STATUS.md` (B6).

## 2. Arquitetura dos coletores

Um conector independente por plataforma (`aei_collectors` em `apps/ai/`):

- Identificação da plataforma + configuração independente (credenciais por ambiente, nunca no código).
- Autenticação via token/key de ambiente; ausência → estado `requires_credentials`, nunca simulação.
- Controlo de frequência (rate limit por plataforma), agendamento, paginação, retentativas com backoff, registo de execuções, última coleta, deduplicação por `ContentHash` + `ExternalContentId`, métricas de sucesso/falha.
- **O agendador corre fora da API HTTP** — distribui trabalho aos coletores; a API apenas consulta estado.

## 3. Dados coletados (conforme permissão de cada plataforma)

Publicações, vídeos, descrições/legendas, comentários e respostas públicos, data/hora, identificador público do conteúdo, página/canal/perfil de origem, URL original, curtidas/reações, partilhas, visualizações, contagem de comentários, idioma, interações públicas.

**Três estados distintos, nunca confundidos:** informação indisponível ≠ não coletada ≠ valor zero. O modelo `SocialContent` preserva `null` para indisponível e só usa `0` quando a plataforma reporta zero.

## 4. Modelo normalizado `SocialContent`

`Platform`, `ExternalContentId`, `ExternalAuthorId` (quando permitido), `ContentType`, `TextContent`, `Description`, `PublishedAt`, `CollectedAt`, `OriginalUrl`, `EngagementMetrics` (likes/shares/views/comments), `Language`, `SourceReference`, `RawPayloadReference` (payload bruto em MinIO quando permitido), `ContentHash`, `IsDuplicate`.

Os identificadores originais e a procedência são sempre preservados; campos específicos de plataforma não são descartados (payload bruto).

## 5. Catálogo de monitorização

Alvos administráveis: páginas oficiais, canais, perfis públicos, candidatos, partidos, coligações, figuras públicas, temas e termos de interesse eleitoral, eventos públicos.

- Associação fonte↔candidato/partido/tema é **editorial**, nunca automática — uma menção não implica apoio.
- `MonitorTarget` tem `kind` (page|channel|profile|term|keyword|event|theme), `reference`, associações opcionais e flag `active`.
- Gestão via painel admin (Entrega 6); seed inicial com fontes oficiais conhecidas.

## 6. Eventos Kafka (versionados, envelope padrão)

| Tópico | Evento | Quando |
|---|---|---|
| `aei.social.raw.v1` | `SocialContent.Collected.v1` | Publicação coletada |
| `aei.social.validated.v1` | `SocialContent.Validated.v1` | Passou validação/normalização |
| `aei.social.rejected.v1` | `SocialContent.Rejected.v1` | Rejeitada (schema/dedup/qualidade) |
| `aei.social.metrics.updated.v1` | `SocialContent.MetricsUpdated.v1` | Atualização periódica de engajamento |
| `aei.social.collection.failed.v1` | `SocialContent.CollectionFailed.v1` | Falha de coleta numa fonte |

Ingestão de publicações e atualização de métricas são **fluxos separados**. Cada evento inclui plataforma, identificador externo, data de coleta, origem e `CorrelationId`.

## 7. Coleta contínua

- Coleta inicial → incremental → atualização de métricas → reprocessamento → retomada após falhas.
- Fontes indisponíveis monitorizadas (estado `requires_credentials`/erro consecutivo → alerta).
- Limites de API respeitados por plataforma; backoff em erros transitórios.
- Histórico de execuções por coletor (sucesso, falha, itens, correlação).

## 8. Conformidade e limitações

- Apenas APIs oficiais e conteúdo público acessível; **sem contorno de autenticação, controles de acesso ou limites técnicos**.
- Sem mensagens privadas, grupos fechados ou conteúdo restrito.
- Respeito pelos termos de cada plataforma; payload bruto só quando permitido.
- Limitações de acesso documentadas por plataforma (tabela §1) e no catálogo de fontes.
- Viés de cobertura declarado publicamente: quem usa redes ≠ eleitorado.

## 9. Métricas de coleta

Por plataforma e por alvo: execuções, itens coletados/rejeitados, taxa de sucesso, latência, última coleta bem-sucedida, itens duplicados bloqueados, erros por tipo. Base para dashboards admin e alertas.

## 10. Critérios de conclusão da Entrega 7

- [ ] 4 coletores estruturados com config/auth/rate-limit/retry/paginação/logs/dedup/métricas — **código existe, build/runtime a verificar**
- [ ] Modelo `SocialContent` + normalizadores por plataforma — implementado, 8 testes passam
- [ ] Catálogo de monitorização administrável — implementado (SQLite dev; PostgreSQL na integração)
- [ ] 5 eventos Kafka `aei.social.*` definidos — implementado; publicação real pendente de broker em runtime
- [ ] Scheduler fora da API HTTP — implementado
- [ ] **Pendente**: credenciais/aprovações (B6) para coleta real; TikTok provavelmente inviável sem parceria
- [ ] **Pendente**: persistência PostgreSQL das publicações + consumer Kafka → BD (workers da arquitetura)
