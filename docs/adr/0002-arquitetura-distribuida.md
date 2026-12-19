# ADR 0002 — Arquitetura distribuída, paralela e resiliente (8 domínios)

- **Estado:** Aceite como direção (decisões detalhadas de cada domínio continuam pendentes em ADRs próprios)
- **Data:** 2026-12-19
- **Decisores:** Paulo

## Contexto

O AEI vai processar grandes volumes de dados de redes sociais e executar pipelines de IA. Era necessário definir a arquitetura antes de qualquer código, para evitar decisões ad-hoc ("vibe coding"). O projeto assume também um objetivo pedagógico: servir de laboratório prático de arquiteturas distribuídas e paralelas.

## Decisão

O AEI será projetado segundo três objetivos:

1. **Distribuído** — serviços e máquinas colaboram sem depender de um processo central único.
2. **Paralelo** — múltiplas tarefas simultâneas, respeitando hardware e dependências entre etapas.
3. **Resiliente** — falha de um componente não corrompe dados; trabalhos são recuperados.

A arquitetura é organizada em **8 domínios** (detalhados em [../architecture/DISTRIBUTED_ARCHITECTURE.md](../architecture/DISTRIBUTED_ARCHITECTURE.md)):

01 Ingestão distribuída · 02 Mensageria e orquestração · 03 Processamento paralelo · 04 Dados distribuídos · 05 IA distribuída · 06 Resiliência e consistência · 07 Infraestrutura e escalabilidade · 08 Segurança e governança.

### Princípio fundamental

**Cada componente distribuído precisa resolver um problema real e ter justificativa arquitetural.** Não se instalam Kafka, Kubernetes ou dezenas de serviços apenas para "dizer que o sistema é distribuído". O documento mestre inclui para cada domínio as decisões pendentes e a tabela de falhas→comportamento.

## Consequências

- **Positivas:** arquitetura definida antes do código; decisões rastreáveis via ADRs; base sólida para estudo de sistemas distribuídos.
- **Negativas/custos:** maior disciplina exigida — cada componente novo exige justificativa; documentação a manter atualizada.
- Toda a-stack continua **proposta** até aprovação dos ADRs específicos (0001 stack/broker pendente).

## Pendências

Os 7 ADRs do roadmap no documento mestre (stack/broker, fontes de dados, modelo de dados, IA distribuída, resiliência, privacidade/editorial, Kubernetes).
