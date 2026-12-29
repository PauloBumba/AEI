import { L, today } from "../theme";
import PageShell from "../components/ui/PageShell";
import { SourceChip } from "../components/ui/States";

const SECTIONS: Record<string, { kicker: string; title: string; description: string; items: [string, string][] }> = {
  fontes: {
    kicker: "Documentação",
    title: "Fontes",
    description: "Catálogo de origens do portal — cada indicador identifica a sua fonte, período e data de atualização.",
    items: [
      ["CNE — Comissão Nacional Eleitoral", "Resultados oficiais, convocatórias, material eleitoral. Fonte primária de resultados."],
      ["Partidos políticos", "Programas, comunicados e declarações oficiais."],
      ["Órgãos de comunicação", "Notícias e declarações públicas indexadas."],
      ["Plataformas sociais", "Publicações públicas via APIs aprovadas (Facebook, TikTok, YouTube, X)."],
      ["Instituto Nacional de Estatística (INE)", "Projeções populacionais por província."],
    ],
  },
  metodologia: {
    kicker: "Documentação",
    title: "Metodologia",
    description: "Como os dados são recolhidos, medidos e apresentados — incluindo limitações declaradas.",
    items: [
      ["Resultados oficiais", "Publicados exclusivamente a partir do CNE — nunca misturados com estimativas."],
      ["Índice de atenção", "engagement × (1+sentimento) por província; ponderado por população INE."],
      ["Previsões", "atenção ponderada + prior 2022 onde falta sinal + blend com sondagem calibrada. Incerteza declarada."],
      ["Regra fundamental", "atenção ≠ intenção de voto; menções ≠ votos; localização só com evidência."],
      ["Modelos", "versionados em PredictionModels; cada run guarda inputs, método e limitações."],
    ],
  },
  sobre: {
    kicker: "Documentação",
    title: "Sobre o AEI",
    description: "Quem somos, o que fazemos e o que não fazemos — transparência total sobre método e limites.",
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
    <PageShell
      kicker={s.kicker}
      title={s.title}
      description={s.description}
      meta={<SourceChip source="Documentação AEI" updated={today()} />}
    >
      <div style={{ display: "grid", gap: "0.9rem", maxWidth: 720 }}>
        {s.items.map(([t, d]) => (
          <section key={t} className="aei-panel">
            <h2 style={{ fontWeight: 720, fontSize: "1rem", letterSpacing: "-0.01em", margin: 0 }}>{t}</h2>
            <div style={{ color: L.muted, fontSize: "0.86rem", marginTop: "0.45rem", lineHeight: 1.7 }}>{d}</div>
          </section>
        ))}
      </div>
    </PageShell>
  );
}
