# ADR 0008 — Kubernetes: quando (e se) adotar

- **Estado:** Adiado — decisão explícita de **não decidir agora**
- **Data:** 2026-12-19
- **Decisores:** Paulo

## Contexto

O documento mestre (domínio 07) lista Kubernetes como candidato. A decisão consciente do projeto é não instalar orquestração pesada sem necessidade real — princípio "cada componente resolve um problema real".

## Proposta

| Fase | Infra | Gatilho para rever |
|---|---|---|
| Piloto (Fases 1–4) | **Docker Compose** num servidor | — |
| Crescimento (Fases 5–6) | Compose em 2+ máquinas ou Compose+Swarm | Precisar de >1 nó, auto-scaling, ou deploy sem downtime |
| Escala | **Kubernetes** | Volume de eventos, nº de nós, necessidade de self-healing multi-máquina |

Critérios objetivos para migrar para K8s (qualquer um):
- Mais de 2 máquinas a servir produção
- Necessidade de auto-scaling por lag de fila (HPA)
- Deploy sem downtime obrigatório
- Equipa disponível para operar K8s (on-call, upgrades)

## Consequências

- **Positivas:** simplicidade operacional no piloto; foco em produto, não em infra; evita a armadilha "K8s para aprender K8s".
- **Negativas:** migração futura tem custo; algumas decisões (service discovery, config) serão refeitas.
- Mitigação: manter Dockerfiles e Compose limpos e portáveis desde o dia 1; usar variáveis de ambiente (12-factor) para que nada fique acoplado ao Compose.

## Pendências

- Rever este ADR quando a Fase 5 começar ou quando o primeiro gatilho disparar.
