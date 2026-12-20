import { useEffect, useState } from "react";
import { C, L, cardL, micro, microL, table, td, th, pageLight, panelDark, wrap, api } from "../theme";

type PollResult = { Id: number; Percentage: number; MarginOfError: number | null; candidate?: string | null };
type Poll = {
  Id: number; Pollster: string; FieldworkStart: string; FieldworkEnd: string;
  SampleSize: number; Methodology: string | null; SourceReference: string | null;
  results: PollResult[];
};

export default function Pesquisas() {
  const [polls, setPolls] = useState<Poll[]>([]);
  useEffect(() => { api<Poll[]>("/api/polls").then(p => setPolls(p ?? [])); }, []);

  return (
    <main style={pageLight}><div style={wrap}>
      <div style={{ marginBottom: "1.4rem" }}>
        <div style={microL}>Pesquisas e indicadores</div>
        <h1 style={{ fontSize: "1.4rem", margin: "0.3rem 0" }}>Sondagens com metodologia e origem</h1>
        <p style={{ color: L.muted, fontSize: "0.85rem", maxWidth: 620 }}>
          Âncora de calibração das previsões. Pesquisas voluntárias não são apresentadas como representativas.
        </p>
      </div>

      {polls.length === 0 && <div style={{ ...cardL, color: L.muted }}>Sem sondagens registadas.</div>}
      {polls.map(poll => (
        <div key={poll.Id} style={{ ...panelDark, marginBottom: "0.9rem" }}>
          <div style={{ display: "flex", justifyContent: "space-between", alignItems: "baseline", flexWrap: "wrap", gap: "0.5rem" }}>
            <div>
              <strong>{poll.Pollster}</strong>
              <span style={{ ...micro, marginLeft: "0.7rem" }}>{poll.SampleSize} entrevistas</span>
            </div>
            <span style={{ ...micro, color: C.faint }}>
              campo {new Date(poll.FieldworkStart).toLocaleDateString("pt-AO")} → {new Date(poll.FieldworkEnd).toLocaleDateString("pt-AO")}
            </span>
          </div>
          <div style={{ color: C.faint, fontSize: "0.72rem", marginTop: "0.3rem" }}>
            {poll.Methodology ?? "metodologia não especificada"} · fonte: {poll.SourceReference ?? "—"}
          </div>
          <table style={{ ...table, marginTop: "0.7rem" }}>
            <thead><tr>{["Candidato", "%", "Margem de erro"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
            <tbody>{[...poll.results].sort((a, b) => b.Percentage - a.Percentage).map(r => (
              <tr key={r.Id}>
                <td style={td}>{r.candidate}</td>
                <td style={{ ...td, fontWeight: 600 }}>{Number(r.Percentage).toFixed(1)}%</td>
                <td style={{ ...td, color: C.muted }}>{r.MarginOfError != null ? `±${Number(r.MarginOfError).toFixed(1)}pp` : "—"}</td>
              </tr>))}
            </tbody>
          </table>
        </div>
      ))}
    </div></main>
  );
}
