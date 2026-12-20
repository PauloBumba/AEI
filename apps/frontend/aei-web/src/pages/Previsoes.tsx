import { useEffect, useState } from "react";
import { C, L, cardL, micro, microL, table, td, tdL, th, pageLight, panelDark, wrap, api } from "../theme";

type Prediction = {
  run: { id: number; runAt: string; model?: { name: string; version: string } };
  estimates: { id: number; pointEstimate: number; lowerBound: number; upperBound: number;
               uncertaintyNote: string; candidate?: { fullName: string } }[];
  scenarios: { id: number; name: string; probability: number; assumptions: string }[];
};
type AiProvider = { Name: string; Kind: string; Priority: number; Enabled: boolean; MonthlyTokenBudget: number | null };

export default function Previsoes() {
  const [pr, setPr] = useState<Prediction | null>(null);
  const [providers, setProviders] = useState<AiProvider[]>([]);

  useEffect(() => {
    api<Prediction>("/api/predictions/latest").then(setPr);
    api<AiProvider[]>("/api/ai/providers").then(p => setProviders(p ?? []));
  }, []);

  if (!pr) return <main style={pageLight}><div style={wrap}><div style={cardL}>A carregar previsões…</div></div></main>;

  return (
    <main style={pageLight}><div style={wrap}>
      <div style={{ marginBottom: "1.4rem" }}>
        <div style={microL}>2027 · Previsões</div>
        <h1 style={{ fontSize: "1.4rem", margin: "0.3rem 0" }}>Estimativas de cenários com incerteza</h1>
        <p style={{ color: L.muted, fontSize: "0.85rem", maxWidth: 640 }}>
          {pr.run.model?.name} v{pr.run.model?.version} · run #{pr.run.id} ·{" "}
          {new Date(pr.run.runAt).toLocaleString("pt-AO")}
        </p>
      </div>

      <div style={{ display: "grid", gridTemplateColumns: "1.3fr 1fr", gap: "0.9rem", marginBottom: "0.9rem" }}>
        <div style={panelDark}>
          <div style={micro}>Estimativas por candidato</div>
          <table style={{ ...table, marginTop: "0.6rem" }}>
            <thead><tr>{["Candidato", "Estimativa", "Intervalo", "Base"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
            <tbody>{pr.estimates.map((e, i) => (
              <tr key={e.id} style={{ background: i === 0 ? C.accentDim ?? "transparent" : "transparent" }}>
                <td style={td}>{e.candidate?.fullName}</td>
                <td style={{ ...td, fontWeight: 700, color: i === 0 ? C.accent : C.text }}>{e.pointEstimate.toFixed(1)}%</td>
                <td style={{ ...td, color: C.muted }}>[{e.lowerBound.toFixed(1)} – {e.upperBound.toFixed(1)}]</td>
                <td style={{ ...td, color: C.faint, fontSize: "0.72rem" }}>{e.uncertaintyNote}</td>
              </tr>))}
            </tbody>
          </table>
        </div>
        <div style={panelDark}>
          <div style={micro}>Cenários</div>
          <div style={{ marginTop: "0.7rem" }}>
            {pr.scenarios.map(s => (
              <div key={s.id} style={{ marginBottom: "0.8rem" }}>
                <div style={{ display: "flex", justifyContent: "space-between", fontSize: "0.85rem", marginBottom: 4 }}>
                  <span>{s.name}</span><strong style={{ color: C.accent }}>{(s.probability * 100).toFixed(0)}%</strong>
                </div>
                <div style={{ background: C.border, borderRadius: 99, height: 5, overflow: "hidden" }}>
                  <div style={{ background: `linear-gradient(90deg, ${C.accent}, #f5d67a)`, height: 5, borderRadius: 99, width: `${s.probability * 100}%`, transition: "width 0.6s" }} />
                </div>
                <div style={{ color: C.faint, fontSize: "0.7rem", marginTop: 3 }}>{s.assumptions}</div>
              </div>))}
          </div>
        </div>
      </div>

      <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: "0.9rem" }}>
        <div style={cardL}>
          <div style={microL}>Metodologia</div>
          <ul style={{ color: L.muted, fontSize: "0.8rem", paddingLeft: "1.1rem", marginTop: "0.6rem", lineHeight: 1.7 }}>
            <li>Atenção = engagement × (1+sentimento), por província</li>
            <li>Ponderada por população INE (~33M, 21 províncias)</li>
            <li>Províncias sem sinal → resultado oficial 2022 (prior)</li>
            <li>Blend com sondagem mais recente (peso calibrado)</li>
            <li>Incerteza ±15pp, aperta com volume de dados</li>
          </ul>
        </div>
        <div style={cardL}>
          <div style={microL}>Cadeia de IA (fallback)</div>
          <table style={{ ...table, marginTop: "0.6rem" }}>
            <tbody>{providers.map(p => (
              <tr key={p.Name}>
                <td style={{ ...tdL, color: L.faint }}>{p.Priority}</td>
                <td style={tdL}>{p.Name}</td>
                <td style={{ ...tdL, color: L.muted }}>{p.Kind}</td>
                <td style={tdL}>
                  <span style={{
                    fontSize: "0.72rem", padding: "0.15rem 0.55rem", borderRadius: 99,
                    background: p.Enabled ? "rgba(21,127,114,0.12)" : L.bg,
                    color: p.Enabled ? L.green : L.muted,
                  }}>{p.Enabled ? "ativo" : "off"}</span>
                </td>
              </tr>))}
            </tbody>
          </table>
        </div>
      </div>

      <p style={{ color: L.faint, fontSize: "0.75rem", marginTop: "1.2rem", lineHeight: 1.6 }}>
        <strong style={{ color: L.muted }}>Disclaimer:</strong> estas são estimativas do modelo AEI com incerteza
        declarada — não são resultados oficiais nem sondagens. Atenção social mede visibilidade,
        não intenção de voto. Resultados provisórios/definitivos vêm exclusivamente do CNE.
      </p>
    </div></main>
  );
}
