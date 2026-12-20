# AEI — Diagramas

Fonte canónica dos diagramas do projeto em formato [Mermaid](https://mermaid.js.org/) (`.mmd`).

## Ficheiros

| Ficheiro | Conteúdo | Deriva de |
|---|---|---|
| `erd.mmd` | DER completo (visão geral) | `docs/architecture/ERD.md` |
| `erd-eleitoral.mmd` | DER — domínio eleitoral **com atributos** (pessoas, partidos, eleições, resultados, território) | `erd.mmd` |
| `erd-fontes.mmd` | DER — fontes e proveniência **com atributos** | `erd.mmd` |
| `erd-social.mmd` | DER — sinais públicos / redes sociais **com atributos** | `erd.mmd` |
| `erd-preditivo.mmd` | DER — predições, cenários, backtesting **com atributos** | `erd.mmd` |
| `architecture.mmd` | Arquitetura geral da plataforma (2 diagramas) | `docs/architecture/PLATFORM_ARCHITECTURE.md` |
| `use-cases.mmd` | Casos de uso e fluxos (4 diagramas) | `docs/architecture/USE_CASES.md` |
| `product-map.mmd` | Mapa do produto | `docs/product/PRODUCT_MASTER.md` |
| `tables-map.mmd` | Mapa visual das ~62 tabelas e relacionamentos por domínio | `docs/data/TABLE_INVENTORY.md` |

## Como usar

- **Visualizar**: abrir em <https://mermaid.live> (colar o conteúdo) ou usar a extensão Mermaid do editor.
- **GitHub**: `.mmd` não renderiza diretamente — os diagramas continuam embutidos nos `.md` de origem; estes ficheiros são a fonte para exportar PNG/SVG ou partilhar.
- **Editar**: preferir editar o `.mmd` e sincronizar o bloco mermaid no documento de origem (ou vice-versa — manter consistência).

## Regra

Todo o diagrama novo do projeto entra primeiro aqui (`docs/diagrams/`) e depois é referenciado no documento temático. Não duplicar diagramas divergentes.
