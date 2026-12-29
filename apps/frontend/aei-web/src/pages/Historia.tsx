import { useEffect, useState } from "react";
import { C, api, today } from "../theme";
import PageShell from "../components/ui/PageShell";
import { EmptyState, ErrorState, LoadingBlock, PartialNotice, SourceChip } from "../components/ui/States";

type ElectionResult = {
  Id: number; Percentage: number; Votes: number;
  Candidate?: { FullName: string; Party?: { Name: string; Acronym?: string } };
  Province?: { Name: string } | null;
};
type Election = { Id: number; Year: number; Type?: string };
type Hist = { election: { Year: number }; results: ElectionResult[] };
type Status = "loading" | "ok" | "error";

export default function Historia() {
  const [elections, setElections] = useState<Election[]>([]);
  const [year, setYear] = useState(2022);
  const [hist, setHist] = useState<Hist | null>(null);
  const [status, setStatus] = useState<Status>("loading");
  const [attempt, setAttempt] = useState(0);

  useEffect(() => { api<Election[]>("/api/elections").then(e => setElections(e ?? [])); }, []);
  useEffect(() => {
    let alive = true;
    api<Hist>(`/api/elections/${year}/results`).then(h => {
      if (!alive) return;
      setHist(h);
      setStatus(h ? "ok" : "error");
    });
    return () => { alive = false; };
  }, [year, attempt]);

  const national = hist?.results.filter(r => !r.Province).sort((a, b) => b.Percentage - a.Percentage) ?? [];
  const byProv = new Map<string, ElectionResult[]>();
  (hist?.results ?? []).filter(r => r.Province).forEach(r => {
    const n = r.Province!.Name;
    byProv.set(n, [...(byProv.get(n) ?? []), r]);
  });
  const leader = national[0];

  return (
    <PageShell
      kicker="História eleitoral"
      title="1992 — 2022"
      description="Resultados oficiais CNE por eleição e província — a âncora de calibração das estimativas 2027."
      meta={<SourceChip source="CNE — Comissão Nacional Eleitoral" period="ciclos 1992–2022" />}
    >
      <div className="aei-filterbar">
        <span className="aei-filterbar-label">Ciclo</span>
        {elections.map(e => (
          <button key={e.Id} type="button" className="aei-chip"
            aria-pressed={year === e.Year}
            onClick={() => { setYear(e.Year); setStatus("loading"); }}>
            {e.Year}
          </button>
        ))}
        {elections.length === 0 && status === "loading" && (
          <span style={{ color: "var(--aei-faint)", fontSize: "0.8rem" }}>A carregar ciclos…</span>
        )}
      </div>

      {status === "loading" && <LoadingBlock label={`A carregar resultados de ${year}…`} lines={5} />}
      {status === "error" && (
        <ErrorState message={`Não foi possível carregar os resultados de ${year}.`} onRetry={() => { setStatus("loading"); setAttempt(a => a + 1); }} />
      )}

      {status === "ok" && national.length === 0 && (
        <EmptyState
          title="Sem dados carregados"
          message={`Sem resultados detalhados para ${year} — ingestão pendente (fonte: CNE).`}
        />
      )}

      {status === "ok" && national.length > 0 && (
        <>
          {leader && (
            <p className="aei-takeaway" style={{ marginTop: 0, marginBottom: "1.1rem", maxWidth: "72ch" }}>
              Ciclo {hist?.election.Year}: {leader.Candidate?.FullName} encabeça o resultado nacional com{" "}
              {leader.Percentage.toFixed(2)}% — detalhe territorial em {byProv.size} de 21 províncias.
            </p>
          )}
          <PartialNotice available={byProv.size} total={21} noun="províncias" />
          <div className="grid">
            <section className="aei-panel col-12 md:col-5">
              <header style={{ marginBottom: "0.85rem" }}>
                <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                  Nacional · {hist?.election.Year}
                </div>
                <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>Resultado declarado</h2>
              </header>
              <table className="aei-table">
                <caption className="aei-vh">Resultado nacional de {hist?.election.Year}</caption>
                <thead>
                  <tr>
                    <th scope="col">Candidato</th>
                    <th scope="col">Partido</th>
                    <th scope="col" className="num">%</th>
                  </tr>
                </thead>
                <tbody>{national.map((r, i) => (
                  <tr key={r.Id}>
                    <td style={{ fontWeight: i === 0 ? 700 : 500, whiteSpace: "nowrap" }}>{r.Candidate?.FullName}</td>
                    <td style={{ whiteSpace: "nowrap" }}>
                      <span style={{ fontWeight: 700, color: "var(--aei-accent-text)" }}>
                        {r.Candidate?.Party?.Acronym ?? r.Candidate?.Party?.Name ?? "—"}
                      </span>
                    </td>
                    <td className="num pct">{r.Percentage.toFixed(2)}%</td>
                  </tr>))}
                </tbody>
              </table>
            </section>

            <section className="aei-panel col-12 md:col-7">
              <header style={{ marginBottom: "0.85rem" }}>
                <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                  Território · {hist?.election.Year}
                </div>
                <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>Top 2 por província</h2>
              </header>
              <div style={{ maxHeight: 420, overflowY: "auto" }}>
                {[...byProv.entries()].sort().map(([prov, rs]) => {
                  const top2 = [...rs].sort((a, b) => b.Percentage - a.Percentage).slice(0, 2);
                  return (
                    <div key={prov} className="aei-rank" style={{ borderBottom: `1px solid ${C.border}`, borderRadius: 0 }}>
                      <span style={{ flex: 1, minWidth: 0, fontWeight: 600, fontSize: "0.84rem" }}>{prov}</span>
                      <span style={{ color: C.muted, fontSize: "0.8rem", textAlign: "right" }}>
                        {top2.map((r, i) => (
                          <span key={r.Id} style={{ marginLeft: i ? "0.8rem" : 0, color: i === 0 ? "var(--aei-accent-text)" : C.muted, fontWeight: i === 0 ? 700 : 500 }}>
                            {r.Candidate?.Party?.Acronym ?? r.Candidate?.Party?.Name} {r.Percentage.toFixed(1)}%
                          </span>
                        ))}
                      </span>
                    </div>
                  );
                })}
              </div>
            </section>
          </div>
          <p className="aei-source" style={{ marginTop: "0.9rem" }}>
            CNE · resultados por eleição · atual. {today()}
          </p>
        </>
      )}
    </PageShell>
  );
}
