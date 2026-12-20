import { useEffect, useState } from "react";
import { C, L, card, micro, microL, table, td, th, pageLight, panelDark, wrap, fmt, sent, api } from "../theme";

type Attention = {
  EntityReference: string; PublicationsCount: number;
  TotalEngagement: number; SentimentScore: number | null; WindowStart: string;
};
type Pipeline = { publications: number; analyses: number; entityLinks: number; recentRuns: { id: number; platform: string; status: string; startedAt: string }[] };

export default function Sinais() {
  const [attention, setAttention] = useState<Attention[]>([]);
  const [pipeline, setPipeline] = useState<Pipeline | null>(null);
  const [err, setErr] = useState("");

  const load = async () => {
    const [a, p] = await Promise.all([
      api<Attention[]>("/api/signals/attention"),
      api<Pipeline>("/api/pipeline/status"),
    ]);
    if (!a && !p) setErr("API offline"); else setErr("");
    setAttention(a ?? []); setPipeline(p);
  };
  useEffect(() => { load(); const t = setInterval(load, 15000); return () => clearInterval(t); }, []);

  return (
    <main style={pageLight}><div style={wrap}>
      <div style={{ marginBottom: "1.4rem", display: "flex", justifyContent: "space-between", alignItems: "baseline" }}>
        <div>
          <div style={microL}>2027 · Sinais e atenção</div>
          <h1 style={{ fontSize: "1.4rem", margin: "0.3rem 0" }}>Índice de atenção digital</h1>
          <p style={{ color: L.muted, fontSize: "0.85rem", maxWidth: 620 }}>
            Menções, engajamento e sentimento por entidade — <strong>atenção ≠ intenção de voto</strong>.
            Localização só com evidência própria.
          </p>
        </div>
        <span style={{ ...microL, color: err ? L.red : L.green }}>{err || "ao vivo · 15s"}</span>
      </div>

      {pipeline && (
        <div style={{ ...panelDark, display: "flex", gap: "1rem", marginBottom: "1.2rem", flexWrap: "wrap", alignItems: "center" }}>
          {[["Publicações", pipeline.publications], ["Análises IA", pipeline.analyses], ["Ligações", pipeline.entityLinks]].map(([l, v]) => (
            <div key={l as string} style={{ ...card, padding: "0.6rem 1rem" }}>
              <span style={micro}>{l}</span> <strong style={{ marginLeft: 6 }}>{fmt(v as number)}</strong>
            </div>
          ))}
        </div>
      )}

      <div style={panelDark}>
        <div style={micro}>Últimos 7 dias · agregado por entidade</div>
        <table style={{ ...table, marginTop: "0.6rem" }}>
          <thead><tr>{["Entidade", "Publicações", "Engagement", "Sentimento", "Janela"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
          <tbody>{attention.map((a, i) => (
            <tr key={i}>
              <td style={td}>{a.EntityReference}</td>
              <td style={td}>{fmt(a.PublicationsCount)}</td>
              <td style={td}>{fmt(a.TotalEngagement)}</td>
              <td style={{ ...td, color: (a.SentimentScore ?? 0) >= 0 ? C.green : C.red, fontWeight: 600 }}>{sent(a.SentimentScore)}</td>
              <td style={{ ...td, color: C.faint }}>{new Date(a.WindowStart).toLocaleString("pt-AO", { day: "2-digit", month: "2-digit", hour: "2-digit" })}</td>
            </tr>))}
          </tbody>
        </table>
      </div>

      {pipeline?.recentRuns.length ? (
        <div style={{ ...panelDark, marginTop: "0.9rem" }}>
          <div style={micro}>Runs de coleta</div>
          <table style={{ ...table, marginTop: "0.6rem" }}>
            <thead><tr>{["Run", "Plataforma", "Estado", "Início"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
            <tbody>{pipeline.recentRuns.map(r => (
              <tr key={r.id}>
                <td style={{ ...td, color: C.faint }}>#{r.id}</td>
                <td style={td}>{r.platform}</td>
                <td style={{ ...td, color: r.status === "completed" ? C.green : C.accent }}>{r.status}</td>
                <td style={{ ...td, color: C.muted }}>{new Date(r.startedAt).toLocaleString("pt-AO")}</td>
              </tr>))}
            </tbody>
          </table>
        </div>
      ) : null}
    </div></main>
  );
}
