import { L, cardL, microL, pageLight, wrap } from "../theme";

const SECTIONS: Record<string, { title: string; items: [string, string][] }> = {
  fontes: {
    title: "Fontes",
    items: [
      ["CNE — Comissão Nacional Eleitoral", "Resultados oficiais, convocatórias, material eleitoral. Fonte primária de resultados."],
      ["Partidos políticos", "Programas, comunicados e declarações oficiais."],
      ["Órgãos de comunicação", "Notícias e declarações públicas indexadas."],
      ["Plataformas sociais", "Publicações públicas via APIs aprovadas (Facebook, TikTok, YouTube, X)."],
      ["Instituto Nacional de Estatística (INE)", "Projeções populacionais por província."],
    ],
  },
  metodologia: {
    title: "Metodologia",
    items: [
      ["Resultados oficiais", "Publicados exclusivamente a partir do CNE — nunca misturados com estimativas."],
      ["Índice de atenção", "engagement × (1+sentimento) por província; ponderado por população INE."],
      ["Previsões", "atenção ponderada + prior 2022 onde falta sinal + blend com sondagem calibrada. Incerteza declarada."],
      ["Regra fundamental", "atenção ≠ intenção de voto; menções ≠ votos; localização só com evidência."],
      ["Modelos", "versionados em PredictionModels; cada run guarda inputs, método e limitações."],
    ],
  },
  sobre: {
    title: "Sobre o AEI",
    items: [
      ["Missão", "Dar a todos os angolanos acesso a informação eleitoral verificada, medida e explicada — com fonte e com incerteza."],
      ["O que somos", "Uma plataforma cívica de inteligência eleitoral para o ciclo 2027: história, resultados, sinais e previsões."],
      ["O que não somos", "Não somos órgão eleitoral, não publicamos resultados próprios como oficiais, não favorecemos candidatos."],
      ["Transparência", "Toda a metodologia, fontes e limitações estão documentadas e acessíveis."],
    ],
  },
};

export default function Static({ kind }: { kind: keyof typeof SECTIONS }) {
  const s = SECTIONS[kind];
  return (
    <main style={pageLight}><div style={wrap}>
      <div style={{ marginBottom: "1.4rem" }}>
        <div style={microL}>AEI</div>
        <h1 style={{ fontSize: "1.4rem", margin: "0.3rem 0" }}>{s.title}</h1>
      </div>
      <div style={{ display: "grid", gap: "0.8rem", maxWidth: 720 }}>
        {s.items.map(([t, d]) => (
          <div key={t} style={cardL}>
            <div style={{ fontWeight: 650, fontSize: "0.9rem" }}>{t}</div>
            <div style={{ color: L.muted, fontSize: "0.82rem", marginTop: "0.3rem", lineHeight: 1.6 }}>{d}</div>
          </div>
        ))}
      </div>
    </div></main>
  );
}
