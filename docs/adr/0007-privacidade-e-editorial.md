# ADR 0007 — Privacidade, ética e política editorial de previsões

- **Estado:** Proposto — bloqueio B7 depende deste ADR
- **Data:** 2026-12-19
- **Decisores:** Paulo

## Contexto

O AEI analisa conversas políticas de pessoas reais em redes sociais e publica previsões que podem influenciar perceções públicas. Erros ou vieses têm impacto cívico real. A legislação angolana de proteção de dados e os termos das plataformas impõem limites.

## Proposta

### Privacidade por desenho

1. **Só dados públicos** — nada de grupos privados, perfis fechados ou interceptação.
2. **Anonimização imediata**: `author_hash` (HMAC com chave do servidor) substitui identidade; texto é guardado para análise, autor nunca é identificável no output.
3. **Minimização**: guardar só o necessário (texto, métricas públicas, timestamp, geo_hint grosseiro).
4. **Retenção**: conteúdos brutos expiram; processados anonimizados ficam; política publicada.
5. **Direitos**: mecanismo de remoção a pedido (takedown) — mesmo anonimizado, o registo pode ser apagado.

### Ética e vieses

- **Viés de cobertura declarado**: Facebook ≠ Angola; quem não está online está invisível. Toda previsão declara fontes e limitação.
- **Sem microdirecionamento**: o AEI nunca usa dados para segmentar ou influenciar — só observar.
- **Sem dados sensíveis**: filtrar conteúdo sobre saúde, religião, etnia, vida privada — fora do escopo.
- **Human-in-the-loop**: previsões são revistas por humano antes de publicar.

### Política editorial de previsões

Toda previsão publicada inclui obrigatoriamente:

- Data/hora de emissão e versão do modelo
- Fontes de dados utilizadas e volume amostral
- Intervalo de confiança (nunca ponto único)
- Comparação com sondagens/resultados anteriores quando existirem
- Disclaimer: "estimativa baseada em sinais de redes sociais; não é sondagem nem facto"

**Regra de publicação**: sem dados suficientes ou com confiança muito baixa → publicar "dados insuficientes", nunca um número inventado.

## Consequências

- **Positivas:** credibilidade a longo prazo; proteção legal; alinhamento com o princípio editorial do README.
- **Negativas:** limita publicações (às vezes dirá "sem dados suficientes"); anonimização reduz algumas análises (ex.: redes de seguidores).

## Pendências

- Revisão legal da lei angolana de proteção de dados (consultar jurista).
- Termos de uso de cada fonte aprovada (ver ADR 0003).
- Definir limiar mínimo de dados para publicar previsão.
- Processo de takown/correção pública.
