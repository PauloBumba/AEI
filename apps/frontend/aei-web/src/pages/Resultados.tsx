import { useEffect, useState } from "react";
import { useLocation } from "react-router-dom";
import { C, L, cardL, micro, microL, table, td, th, pageLight, panelDark, wrap, fmt, api } from "../theme";

type ElectionResult = {
  Id: number; Percentage: number; Votes: number;
  Candidate?: { FullName: string; Party?: { Name: string } };
  Province?: { Name: string } | null;
};
type Election = { Id: number; Year: number };
type Hist = { election: { Year: number }; results: ElectionResult[] };

export default function Resultados() {
  const [elections, setElections] = useState<Election[]>([]);
  const location = useLocation();
  const initialYear = (location.state as { year?: number } | null)?.year;
  const [year, setYear] = useState<number>(initialYear ?? 2022);
  const [hist, setHist] = useState<Hist | null>(null);
  const [provFilter, setProvFilter] = useState<string>("");

  useEffect(() => { api<Election[]>("/api/elections").then(e => setElections(e ?? [])); }, []);
  useEffect(() => { api<Hist>(`/api/elections/${year}/results`).then(setHist); }, [year]);

  const provinces = [...new Set((hist?.results ?? []).map(r => r.Province?.Name).filter(Boolean))] as string[];
  const national = (hist?.results ?? []).filter(r => !r.Province)
    .sort((a, b) => b.Percentage - a.Percentage);
  const provincial = (hist?.results ?? []).filter(r => r.Province && (!provFilter || r.Province!.Name === provFilter))
    .sort((a, b) => (a.Province!.Name).localeCompare(b.Province!.Name) || b.Percentage - a.Percentage);

  return (
    <main style={pageLight}><div style={wrap}>
      <div style={{ marginBottom: "1.4rem" }}>
        <div style={microL}>Resultados oficiais</div>
        <h1 style={{ fontSize: "1.4rem", margin: "0.3rem 0" }}>Fonte: CNE · nunca misturado com estimativas</h1>
      </div>

      <div style={{ display: "flex", gap: "0.4rem", marginBottom: "1rem", flexWrap: "wrap", alignItems: "center" }}>
        {elections.map(e => (
          <button key={e.Id} onClick={() => { setYear(e.Year); setProvFilter(""); }} style={{
            ...microL, padding: "0.35rem 0.8rem", borderRadius: 99, cursor: "pointer",
            border: `1px solid ${year === e.Year ? L.blue : L.border}`,
            background: year === e.Year ? L.blueSoft : L.surface,
            color: year === e.Year ? L.blue : L.muted,
          }}>{e.Year}</button>
        ))}
        {provinces.length > 0 && (
          <select value={provFilter} onChange={e => setProvFilter(e.target.value)} style={{
            ...microL, marginLeft: "auto", background: L.surface, color: L.text,
            border: `1px solid ${L.border}`, borderRadius: 8, padding: "0.35rem 0.6rem",
          }}>
            <option value="">Todas as províncias</option>
            {provinces.sort().map(p => <option key={p} value={p}>{p}</option>)}
          </select>
        )}
      </div>

      <div style={panelDark}>
        <div style={micro}>Nacional {hist?.election.Year}</div>
        <table style={table}>
          <thead><tr>{["#", "Candidato", "Partido", "Votos", "%"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
          <tbody>{national.map((r, i) => (
            <tr key={r.Id}>
              <td style={{ ...td, color: C.faint }}>{i + 1}</td>
              <td style={td}>{r.Candidate?.FullName}</td>
              <td style={{ ...td, color: C.muted }}>{r.Candidate?.Party?.Name ?? "—"}</td>
              <td style={td}>{r.Votes ? fmt(r.Votes) : "—"}</td>
              <td style={{ ...td, fontWeight: 600 }}>{r.Percentage.toFixed(2)}%</td>
            </tr>))}
          </tbody>
        </table>
      </div>

      {provincial.length > 0 && (
        <div style={{ ...panelDark, marginTop: "0.9rem" }}>
          <div style={micro}>Detalhe por província {hist?.election.Year} · assembleia nacional (CNE)</div>
          <div style={{ maxHeight: 480, overflowY: "auto", marginTop: "0.6rem" }}>
            <table style={table}>
              <thead><tr>{["Província", "Candidato", "Partido", "%"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
              <tbody>{provincial.map(r => (
                <tr key={r.Id}>
                  <td style={td}>{r.Province?.Name}</td>
                  <td style={td}>{r.Candidate?.FullName}</td>
                  <td style={{ ...td, color: C.muted }}>{r.Candidate?.Party?.Name}</td>
                  <td style={{ ...td, fontWeight: 600 }}>{r.Percentage.toFixed(1)}%</td>
                </tr>))}
              </tbody>
            </table>
          </div>
        </div>
      )}
      {hist && !national.length && !provincial.length && (
        <div style={{ ...cardL, marginTop: "0.9rem", color: L.muted, fontSize: "0.85rem" }}>
          Sem dados para {hist.election.Year} — ingestão pendente.
        </div>
      )}
    </div></main>
  );
}
