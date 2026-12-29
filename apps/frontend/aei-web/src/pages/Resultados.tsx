import { useEffect, useState } from "react";
import { useLocation } from "react-router-dom";
import { C, fmt, api, today } from "../theme";
import PageShell from "../components/ui/PageShell";
import { EmptyState, ErrorState, LoadingBlock, PartialNotice, SourceChip } from "../components/ui/States";

type ElectionResult = {
  Id: number; Percentage: number; Votes: number;
  Candidate?: { FullName: string; Party?: { Name: string; Acronym?: string } };
  Province?: { Name: string } | null;
};
type Election = { Id: number; Year: number };
type Hist = { election: { Year: number }; results: ElectionResult[] };
type Status = "loading" | "ok" | "error";

export default function Resultados() {
  const [elections, setElections] = useState<Election[]>([]);
  const location = useLocation();
  const initialYear = (location.state as { year?: number } | null)?.year;
  const [year, setYear] = useState<number>(initialYear ?? 2022);
  const [hist, setHist] = useState<Hist | null>(null);
  const [status, setStatus] = useState<Status>("loading");
  const [attempt, setAttempt] = useState(0);
  const [provFilter, setProvFilter] = useState<string>("");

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

  const provinces = [...new Set((hist?.results ?? []).map(r => r.Province?.Name).filter(Boolean))] as string[];
  const national = (hist?.results ?? []).filter(r => !r.Province)
    .sort((a, b) => b.Percentage - a.Percentage);
  const provincial = (hist?.results ?? []).filter(r => r.Province && (!provFilter || r.Province!.Name === provFilter))
    .sort((a, b) => (a.Province!.Name).localeCompare(b.Province!.Name) || b.Percentage - a.Percentage);

  const leader = national[0];

  return (
    <PageShell
      kicker="Resultados oficiais"
      title={`Assembleia Nacional · ${year}`}
      description="Resultado declarado pela CNE por candidato e por província. Números oficiais — nunca misturados com estimativas AEI."
      meta={<SourceChip source="CNE — Comissão Nacional Eleitoral" period={`ciclo ${year}`} />}
      actions={
        <div className="aei-filterbar" style={{ marginBottom: 0 }}>
          <span className="aei-filterbar-label">Ciclo</span>
          {elections.map(e => (
            <button key={e.Id} type="button" className="aei-chip"
              aria-pressed={year === e.Year}
              onClick={() => { setYear(e.Year); setProvFilter(""); setStatus("loading"); }}>
              {e.Year}
            </button>
          ))}
          {provinces.length > 0 && (
            <>
              <label className="aei-vh" htmlFor="prov-filter">Filtrar por província</label>
              <select id="prov-filter" className="aei-select" value={provFilter}
                onChange={e => setProvFilter(e.target.value)}>
                <option value="">Todas as províncias</option>
                {provinces.sort().map(p => <option key={p} value={p}>{p}</option>)}
              </select>
            </>
          )}
        </div>
      }
    >
      {status === "loading" && <LoadingBlock label={`A carregar resultados de ${year}…`} lines={6} />}
      {status === "error" && (
        <ErrorState message={`Não foi possível carregar os resultados de ${year}.`} onRetry={() => { setStatus("loading"); setAttempt(a => a + 1); }} />
      )}

      {status === "ok" && national.length === 0 && provincial.length === 0 && (
        <EmptyState
          title="Sem dados carregados"
          message={`Sem resultados para ${year} — ingestão pendente (fonte: CNE).`}
        />
      )}

      {status === "ok" && (national.length > 0 || provincial.length > 0) && (
        <>
          {leader && (
            <p className="aei-takeaway" style={{ marginTop: 0, marginBottom: "1.1rem", maxWidth: "72ch" }}>
              {leader.Candidate?.FullName} ({leader.Candidate?.Party?.Acronym ?? leader.Candidate?.Party?.Name ?? "—"})
              lidera o ciclo {hist?.election.Year} com {leader.Percentage.toFixed(2)}% — {fmt(leader.Votes)} votos nacionais declarados.
            </p>
          )}
          <PartialNotice available={provinces.length} total={21} noun="províncias" />
          <section className="aei-panel">
            <header style={{ marginBottom: "0.9rem" }}>
              <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                Nacional · {hist?.election.Year}
              </div>
              <h2 style={{ fontSize: "1.05rem", fontWeight: 720, letterSpacing: "-0.01em", margin: "0.3rem 0 0" }}>
                Resultado declarado pela CNE
              </h2>
            </header>
            <div className="aei-table-scroll" tabIndex={0} role="region" aria-label="Tabela de resultados nacionais">
              <table className="aei-table">
                <caption className="aei-vh">Resultados nacionais da eleição de {hist?.election.Year}, fonte CNE</caption>
                <thead>
                  <tr>
                    <th scope="col" className="rank">#</th>
                    <th scope="col">Candidato</th>
                    <th scope="col">Partido</th>
                    <th scope="col" className="num">Votos</th>
                    <th scope="col" className="num">%</th>
                  </tr>
                </thead>
                <tbody>{national.map((r, i) => (
                  <tr key={r.Id}>
                    <td className="rank">{i + 1}</td>
                    <td style={{ fontWeight: i === 0 ? 700 : 500 }}>{r.Candidate?.FullName}</td>
                    <td style={{ color: C.muted }}>
                      {r.Candidate?.Party?.Acronym && (
                        <span style={{ fontWeight: 700, color: "var(--aei-accent-text)", marginRight: "0.4rem" }}>
                          {r.Candidate.Party.Acronym}
                        </span>
                      )}
                      {r.Candidate?.Party?.Name ?? "—"}
                    </td>
                    <td className="num">{r.Votes ? fmt(r.Votes) : "—"}</td>
                    <td className="num pct">{r.Percentage.toFixed(2)}%</td>
                  </tr>))}
                </tbody>
              </table>
            </div>
          </section>

          {provincial.length > 0 && (
            <section className="aei-panel" style={{ marginTop: "1rem" }}>
              <header style={{ marginBottom: "0.9rem" }}>
                <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                  Território · {hist?.election.Year}
                </div>
                <h2 style={{ fontSize: "1.05rem", fontWeight: 720, letterSpacing: "-0.01em", margin: "0.3rem 0 0" }}>
                  Detalhe por província{provFilter ? ` · ${provFilter}` : ""}
                </h2>
              </header>
              <div className="aei-table-scroll" tabIndex={0} role="region" aria-label="Tabela de resultados por província"
                style={{ maxHeight: 480, overflowY: "auto" }}>
                <table className="aei-table">
                  <caption className="aei-vh">Resultados por província, fonte CNE</caption>
                  <thead>
                    <tr>
                      <th scope="col">Província</th>
                      <th scope="col">Candidato</th>
                      <th scope="col">Partido</th>
                      <th scope="col" className="num">%</th>
                    </tr>
                  </thead>
                  <tbody>{provincial.map((r, i) => {
                    const prov = r.Province?.Name ?? "";
                    const prevProv = i > 0 ? (provincial[i - 1].Province?.Name ?? "") : null;
                    const first = prov !== prevProv;
                    return (
                      <tr key={r.Id} className={first ? "group-start" : undefined}>
                        <td style={{ fontWeight: first ? 700 : 500, whiteSpace: "nowrap" }}>
                          {first ? prov : <span className="aei-vh">{prov}</span>}
                        </td>
                        <td style={{ color: "var(--aei-muted)" }}>{r.Candidate?.FullName}</td>
                        <td style={{ color: C.muted }}>
                          {r.Candidate?.Party?.Acronym && (
                            <span style={{ fontWeight: 700, color: "var(--aei-accent-text)", marginRight: "0.35rem" }}>
                              {r.Candidate.Party.Acronym}
                            </span>
                          )}
                          {r.Candidate?.Party?.Name ?? "—"}
                        </td>
                        <td className="num pct">{r.Percentage.toFixed(1)}%</td>
                      </tr>
                    );
                  })}
                  </tbody>
                </table>
              </div>
            </section>
          )}
          <p className="aei-source" style={{ marginTop: "0.9rem" }}>
            CNE · votos declarados por distrito eleitoral · atual. {today()}
            {provFilter && ` · filtro: ${provFilter}`}
          </p>
          <p style={{ fontSize: "0.75rem", color: C.faint, marginTop: "0.4rem", maxWidth: "72ch" }}>
            Divisão territorial da época da eleição (§7): eleições anteriores a 2024 refletem as províncias em vigor nesse ciclo.
          </p>
        </>
      )}
    </PageShell>
  );
}
