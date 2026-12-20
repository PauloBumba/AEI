# AEI — Especificação do AI Research Desk

> Rota: `/research`. **Público, sem cadastro.** Respostas baseadas **exclusivamente** nos dados e documentos do AEI, com citações verificáveis.

## 1. Experiência

- Interface de pergunta em linguagem natural (português).
- Resposta com: texto, **citações clicáveis** (documento/fonte/resultado específico), indicação de incerteza, limitações.
- O visitante pode abrir os documentos/fonte utilizados na resposta.
- Sem conta → sem histórico persistente; sessão anónima temporária.

## 2. Arquitetura (MVP)

```
Pergunta → FastAPI (rate limit + sessão anónima)
   → classificador de intenção (dados estruturados vs. documental)
   → [estruturado] query PostgreSQL → agrega resultados validados
   → [documental] embedding → pgvector → top-k documentos
   → LLM (Ollama local ou provedor aprovado) → resposta + citações
   → validação de citações (só registos existentes) → resposta
```

- `ResearchCitation` referencia `Document`/`SourceClaim`/`ElectoralResult` existentes — **FK obrigatória**; citação inventada é rejeitada.
- `model_version` registado em cada `ResearchAnswer`.

## 3. Comportamento da IA — regras invioláveis

1. **Só cita o que existe** — nunca inventa fontes, resultados, biografias ou acontecimentos.
2. **Distingue facto de interpretação** — "segundo o documento X..." vs. análise.
3. **Declara ausência** — "não encontrei informação suficiente sobre Y" em vez de improvisar.
4. **Fontes conflitantes** — apresenta ambas as posições com as respetivas fontes; não escolhe silenciosamente.
5. **Nunca** apresenta inferência como resultado oficial; nunca converte menção em intenção de voto.
6. **Nunca** responde sobre conteúdo não publicado (`publication_status=published` apenas).

## 4. Limites de utilização (configuráveis pelo admin)

| Limite | Exemplo configurável |
|---|---|
| Consultas por sessão/IP por hora | ex.: 10/h |
| Tamanho máximo da pergunta | ex.: 500 chars |
| Documentos recuperados por consulta | ex.: top-5 |
| Tokens/consumo por consulta | ex.: cap por provider |
| Concorrência | max requests simultâneos |
| Proteção anti-abuso | CAPTCHA/heurísticas após threshold |

Sessão anónima: `anonymous_token` temporário + `AnonymousUsageRecord` (hash) — **não é conta**; expira.

## 5. Privacidade e retenção

- Sem dados pessoais: IP hasheado, sem perfil, sem cookies de tracking.
- `ResearchSession`/`ResearchQuery`/`ResearchAnswer` retidos por período curto (ex.: 30 dias) para métricas — depois anonimizados/eliminados.
- Logs de uso: contagens, latência, provider — nunca conteúdo das perguntas em claro por defeito.

## 6. Fallback de provedores

Ordem configurável: Ollama local (privacidade, custo zero) → provedor externo aprovado (se existir e dentro dos termos). Se o principal falha → fallback automático + registo. Se ambos falham → mensagem honesta "serviço temporariamente indisponível".

## 7. Avaliação de qualidade

- **Golden dataset**: ~200–500 perguntas reais com respostas esperadas e fontes corretas (construído manualmente na Entrega 5).
- Métricas: % de respostas com citações válidas (alvo 100%), factualidade, taxa de "sem informação" correto, latência.
- Toda resposta pode ser sinalizada pelo visitante ("isto está errado/incompleto") → fila de revisão admin.
- `model_version` em cada resposta permite comparar versões.

## 8. Critérios de aceitação (do módulo)

- Responde perguntas sobre documentos e dados com citações verificáveis.
- Declara quando não há evidência.
- Aplica limites configuráveis.
- Nunca cita registos inexistentes ou não publicados.
- Funciona sem conta.
