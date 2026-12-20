# ADR 0009 — Modelo preditivo: metodologia de previsão de resultados

- **Estado:** **Suspenso / pós-MVP** — revisto em 2026-12-19. A spec v1.2 + módulo 2027 determinam que **o AEI não produz previsões próprias de vencedores** nem converte menções em intenção de voto. Este ADR fica como referência para uma eventual fase futura de "indicadores de atenção pública" — que **não é previsão eleitoral**.
- **Data:** 2026-12-19
- **Decisores:** Paulo
- **Base:** secção 4 de [../architecture/DOMAIN_AND_DATA.md](../architecture/DOMAIN_AND_DATA.md)

## Contexto

O output central do AEI é a estimativa de resultados por partido/província. A pergunta difícil não é técnica (regressão é fácil) mas **metodológica**: sinais de redes sociais não são uma amostra representativa do eleitorado.

## Proposta — abordagem em camadas

### Camada 1 — Sinais (o que medimos)

Por partido × província × período:
- Volume de menções (contagem, deduplicada)
- Sentimento líquido (positivas − negativas)
- Alcance/engagement (partilhas, reactions — proxy de intensidade)
- Narrativas dominantes (tópicos via pgvector)
- Velocidade de propagação (menções/hora — proxy de momentum)

### Camada 2 — Índice de intenção (v1, sem ML pesado)

```
Índice(partido, província, dia) =
    w1·menções_normalizadas + w2·sentimento_líquido + w3·alcance + w4·momentum
```

Pesos `w` calibrados contra dados de 2022 — **o grande problema**: não temos arquivo de redes de 2022. Opções:
- Reconstruir retrospetivamente via APIs (limitado)
- Usar sondagens disponíveis como âncora
- Começar com pesos igualitários e ajustar com dados prospectivos

### Camada 3 — Modelo estatístico (v2, com dados)

Quando houver ≥1 ciclo eleitoral de dados próprios + resultados oficiais:
- Regressão hierárquica (partido × província) com efeitos aleatórios
- Ou gradient boosting sobre os sinais agregados
- Sempre com intervalo de confiança (bootstrap sobre agregados)

### Camada 4 — Publicação

- `predictions` append-only; cada emissão versionada
- Comparação retrospetiva: erro médio absoluto por partido/província vs. resultados oficiais
- Publicar também o **histórico de acertos/falhas** — credibilidade vem de acertar E de errar honestamente

## Riscos metodológicos (a declarar publicamente)

1. **Viés de cobertura**: quem está no Facebook ≠ eleitorado; zonas rurais sub-representadas.
2. **Bots e astroturfing**: contas falsas inflam menções — deteção de inautêntico é subprojeto próprio.
3. **Virality ≠ voto**: tema viral pode não converter em voto.
4. ** shy voter / silêncio**: sentimento online pode não refletir voto secreto.

## Consequências

- **Positivas:** metodologia honesta e publicável; versão 1 simples e explicável (jornalistas entendem); caminho claro para v2.
- **Negativas:** previsões iniciais terão incerteza alta — o produto deve estar preparado para dizer "dados insuficientes".
- **Decisão de produto associada**: o AEI pode demorar 1–2 ciclos eleitorais a ter previsões calibradas — gerir expectativas.

## Pendências

- Obter resultados oficiais 2022 (B5) para calibração mínima.
- Levantar sondagens públicas angolanas como dados auxiliares.
- Desenhar golden dataset de avaliação de sinais (ver ADR 0005).
- Estudo de detetor de bots/comportamento inautêntico (pode ser fase posterior).
