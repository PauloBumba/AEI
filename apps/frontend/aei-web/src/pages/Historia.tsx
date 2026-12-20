import { useEffect, useState } from "react";
import { C, L, card, cardL, micro, microL, table, td, pageLight, panelDark, wrap, api } from "../theme";

type ElectionResult = {
  Id: number; Percentage: number; Votes: number;
  Candidate?: { FullName: string; Party?: { Name: string } };
  Province?: { Name: string } | null;
};
type Election = { Id: number; Year: number; Type?: string };
type Hist = { election: { Year: number }; results: ElectionResult[] };

export default function Historia() {
  const [elections, setElections] = useState<Election[]>([]);
  const [year, setYear] = useState(2022);
  const [hist, setHist] = useState<Hist | null>(null);

  useEffect(() => { api<Election[]>("/api/elections").then(e => setElections(e ?? [])); }, []);
  useEffect(() => {
    api<Hist>(`/api/elections/${year}/results`).then(setHist);
  }, [year]);

  const national = hist?.results.filter(r => !r.Province).sort((a, b) => b.Percentage - a.Percentage) ?? [];
  const byProv = new Map<string, ElectionResult[]>();
  (hist?.results ?? []).filter(r => r.Province).forEach(r => {
    const n = r.Province!.Name;
    byProv.set(n, [...(byProv.get(n) ?? []), r]);
  });

  return (
    <main style={pageLight}><div style={wrap}>
      <div style={{ marginBottom: "1.4rem" }}>
        <div style={microL}>História eleitoral</div>
        <h1 style={{ fontSize: "1.4rem", margin: "0.3rem 0" }}>1992 — 2022</h1>
        <p style={{ color: L.muted, fontSize: "0.85rem" }}>
          Resultados oficiais CNE por eleição e província — base do prior estrutural das previsões 2027.
        </p>
      </div>

      <div style={{ display: "flex", gap: "0.4rem", marginBottom: "1rem", flexWrap: "wrap" }}>
        {elections.map(e => (
          <button key={e.Id} onClick={() => setYear(e.Year)} style={{
            ...microL, padding: "0.35rem 0.8rem", borderRadius: 99, cursor: "pointer",
            border: `1px solid ${year === e.Year ? L.blue : L.border}`,
            background: year === e.Year ? L.blueSoft : L.surface,
            color: year === e.Year ? L.blue : L.muted,
          }}>{e.Year}</button>
        ))}
      </div>

      {hist && national.length > 0 && (
        <div style={panelDark}>
        <div style={{ display: "grid", gridTemplateColumns: "1fr 1.3fr", gap: "0.9rem" }}>
          <div style={card}>
            <div style={micro}>Nacional {hist.election.Year}</div>
            <table style={{ ...table, marginTop: "0.6rem" }}>
              <tbody>{national.map(r => (
                <tr key={r.Id}>
                  <td style={td}>{r.Candidate?.FullName}</td>
                  <td style={{ ...td, color: C.muted }}>{r.Candidate?.Party?.Name}</td>
                  <td style={{ ...td, fontWeight: 600 }}>{r.Percentage.toFixed(2)}%</td>
                </tr>))}
              </tbody>
            </table>
          </div>
          <div style={card}>
            <div style={micro}>Por província · top 2</div>
            <div style={{ maxHeight: 420, overflowY: "auto", marginTop: "0.6rem" }}>
              {[...byProv.entries()].sort().map(([prov, rs]) => {
                const top2 = [...rs].sort((a, b) => b.Percentage - a.Percentage).slice(0, 2);
                return (
                  <div key={prov} style={{ display: "flex", justifyContent: "space-between", fontSize: "0.8rem", padding: "0.32rem 0", borderBottom: `1px solid ${C.border}` }}>
                    <span>{prov}</span>
                    <span style={{ color: C.muted }}>
                      {top2.map((r, i) => (
                        <span key={r.Id} style={{ marginLeft: i ? "0.8rem" : 0, color: i === 0 ? C.accent : C.muted, fontWeight: i === 0 ? 600 : 400 }}>
                          {r.Candidate?.Party?.Name} {r.Percentage.toFixed(1)}%
                        </span>
                      ))}
                    </span>
                  </div>
                );
              })}
            </div>
          </div>
        </div>
        </div>
      )}
      {hist && !national.length && (
        <div style={{ ...cardL, color: L.muted, fontSize: "0.85rem" }}>
          Sem resultados detalhados para {hist.election.Year} — ingestão pendente (fonte: CNE).
        </div>
      )}
    </div></main>
  );
}
