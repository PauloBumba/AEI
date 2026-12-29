import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { C, fmt, api } from "../theme";
import { slugify } from "../data";
import PageShell from "../components/ui/PageShell";
import { EmptyState, ErrorState, LoadingBlock, SourceChip } from "../components/ui/States";

type Row = {
  Id: number;
  Province: { Name: string } | null;
  Candidate: {
    Id: number; FullName: string; BallotName?: string | null;
    Party: { Acronym: string; Name: string } | null;
  } | null;
  Percentage: number | null;
  Votes: number | null;
};
type Hist = { election: { Year: number }; results: Row[] };
type Status = "loading" | "ok" | "error";

type Cand = {
  id: number; ballot: string; full: string;
  party: string | null; partyName: string | null;
  pct: number; votes: number | null; provinces: number;
};

export default function Candidatos() {
  const [hist, setHist] = useState<Hist | null>(null);
  const [status, setStatus] = useState<Status>("loading");
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let alive = true;
    api<Hist>("/api/elections/2022/results").then(h => {
      if (!alive) return;
      setHist(h);
      setStatus(h ? "ok" : "error");
    });
    return () => { alive = false; };
  }, [attempt]);

  const cands = ((): Cand[] => {
    if (!hist) return [];
    const map = new Map<number, Cand>();
    for (const r of hist.results) {
      if (!r.Candidate) continue;
      if (!r.Province) {
        map.set(r.Candidate.Id, {
          id: r.Candidate.Id,
          ballot: r.Candidate.BallotName ?? r.Candidate.FullName,
          full: r.Candidate.FullName,
          party: r.Candidate.Party?.Acronym ?? null,
          partyName: r.Candidate.Party?.Name ?? null,
          pct: r.Percentage ?? 0,
          votes: r.Votes,
          provinces: 0,
        });
      } else {
        const c = map.get(r.Candidate.Id);
        if (c) c.provinces += 1;
      }
    }
    return [...map.values()].sort((a, b) => b.pct - a.pct);
  })();

  const provTotal = new Set((hist?.results ?? []).filter(r => r.Province).map(r => r.Province!.Name)).size;
  const leader = cands[0];

  return (
    <PageShell
      kicker="Candidaturas"
      title="Candidatos · ciclo 2022"
      description="Lista nacional de candidatos com partido, votos, percentagem e presença provincial segundo o CNE. Candidaturas de 2027 serão publicadas quando registadas oficialmente."
      meta={<SourceChip source="CNE — Comissão Nacional Eleitoral" period="eleições gerais de 2022" none={status !== "ok"} />}
      actions={<Link to="/2027/candidatos" className="aei-btn">Ciclo 2027 →</Link>}
    >
      {status === "loading" && <LoadingBlock label="A carregar candidatos…" lines={5} />}
      {status === "error" && (
        <ErrorState message="Não foi possível carregar os candidatos de 2022." onRetry={() => { setStatus("loading"); setAttempt(a => a + 1); }} />
      )}

      {status === "ok" && cands.length === 0 && (
        <EmptyState title="Sem dados carregados" message="Sem candidaturas ingestadas para o ciclo de 2022." />
      )}

      {status === "ok" && cands.length > 0 && (
        <>
          {leader && (
            <p className="aei-takeaway" style={{ marginTop: 0, marginBottom: "1.1rem", maxWidth: "74ch" }}>
              {leader.ballot} ({leader.party ?? "sem partido registado"}) encabeça a lista nacional de 2022 com{" "}
              {leader.pct.toFixed(2)}% — {leader.votes ? fmt(leader.votes) : "—"} votos.
            </p>
          )}
          <section className="aei-panel">
            <header style={{ marginBottom: "0.85rem" }}>
              <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                Lista nacional · CNE 2022
              </div>
              <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>
                {cands.length} candidaturas registadas
              </h2>
            </header>
            <div className="aei-table-scroll" tabIndex={0} role="region" aria-label="Tabela de candidatos">
              <table className="aei-table">
                <caption className="aei-vh">Candidatos nacionais de 2022, fonte CNE</caption>
                <thead>
                  <tr>
                    <th scope="col" className="rank">#</th>
                    <th scope="col">Candidato</th>
                    <th scope="col">Partido</th>
                    <th scope="col" className="num">Votos</th>
                    <th scope="col" className="num">%</th>
                    <th scope="col" className="num">Províncias</th>
                  </tr>
                </thead>
                <tbody>
                  {cands.map((c, i) => (
                    <tr key={c.id}>
                      <td className="rank">{i + 1}</td>
                      <td>
                        <Link to={`/candidatos/${slugify(c.ballot)}`}
                          style={{ fontSize: "0.9rem", fontWeight: i === 0 ? 700 : 600, color: "var(--aei-text)", textDecoration: "none" }}>
                          {c.ballot}
                        </Link>
                        {c.ballot !== c.full && <div style={{ fontSize: "0.72rem", color: C.faint }}>{c.full}</div>}
                      </td>
                      <td style={{ color: C.muted }}>
                        {c.party ? (
                          <span style={{ fontWeight: 700, color: "var(--aei-accent-text)", marginRight: "0.35rem" }}>{c.party}</span>
                        ) : <span style={{ color: C.faint }}>sem partido registado</span>}
                      </td>
                      <td className="num">{c.votes ? fmt(c.votes) : "—"}</td>
                      <td className="num pct" style={i === 0 ? { fontWeight: 750 } : undefined}>{c.pct.toFixed(2)}%</td>
                      <td className="num" style={{ color: C.muted }}>{c.provinces}/{provTotal}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
          <p className="aei-source" style={{ marginTop: "0.85rem" }}>
            Votos e percentagem da lista nacional (CNE 2022). “Províncias” = número de províncias com resultado
            registado para o candidato na divisão do período. <Link to="/partidos" style={{ color: "var(--aei-accent-text)" }}>Ver agregação por partido</Link>.
          </p>
        </>
      )}
    </PageShell>
  );
}
