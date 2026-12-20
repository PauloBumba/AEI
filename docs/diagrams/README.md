# AEI — Diagramas

Fonte canónica dos diagramas do projeto em formato [Mermaid](https://mermaid.js.org/) (`.mmd`).
**Regra: um ficheiro = um diagrama** — ficheiros com vários diagramas falham ao renderizar.

## Ficheiros

### Arquitetura
| Ficheiro | Conteúdo | Deriva de |
|---|---|---|
| `architecture-visao-geral.mmd` | Arquitetura em camadas | `PLATFORM_ARCHITECTURE.md` §1 |
| `architecture-pipeline.mmd` | Pipeline canónico de dados | `PLATFORM_ARCHITECTURE.md` §2 |
| `tables-map.mmd` | Mapa visual das ~62 tabelas por domínio | `TABLE_INVENTORY.md` |

### Casos de uso
| Ficheiro | Conteúdo | Deriva de |
|---|---|---|
| `usecase-atores.mmd` | Diagrama de casos de uso (atores) | `USE_CASES.md` §1 |
| `seq-consulta-resultados.mmd` | Sequência: consulta pública de resultados | `USE_CASES.md` §4 |
| `seq-publicacao-conteudo.mmd` | Sequência: publicação com validação | `USE_CASES.md` §4 |
| `seq-research-desk.mmd` | Sequência: pergunta ao Research Desk | `USE_CASES.md` §4 |
| `seq-ingestao-social.mmd` | Sequência: coleta social → Kafka | `USE_CASES.md` §4 |
| `seq-previsao.mmd` | Sequência: geração de previsão | `USE_CASES.md` §4 |

### Produto
| Ficheiro | Conteúdo | Deriva de |
|---|---|---|
| `product-fluxos.mmd` | Fluxos de navegação do portal | `PRODUCT_MASTER.md` §5 |

### DER (entidade-relacionamento)
| Ficheiro | Conteúdo | Deriva de |
|---|---|---|
| `erd.mmd` | DER completo (visão geral) | `ERD.md` |
| `erd-eleitoral.mmd` | DER eleitoral **com atributos** | `erd.mmd` |
| `erd-fontes.mmd` | DER fontes/proveniência **com atributos** | `erd.mmd` |
| `erd-social.mmd` | DER sinais públicos **com atributos** | `erd.mmd` |
| `erd-preditivo.mmd` | DER predições/backtesting **com atributos** | `erd.mmd` |

## Como usar

- **Visualizar**: abrir em <https://mermaid.live> ou extensão Mermaid do editor.
- **GitHub**: `.mmd` não renderiza nativamente — os diagramas continuam embutidos nos `.md` de origem (que renderizam); estes ficheiros são a fonte canónica para partilhar/exportar.
- **Editar**: preferir editar o `.mmd` e sincronizar o bloco mermaid no documento de origem.

## Regra

Todo o diagrama novo entra primeiro aqui (`docs/diagrams/`) — **um ficheiro por diagrama** — e depois é referenciado no documento temático.
