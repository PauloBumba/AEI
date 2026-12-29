import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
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

export default function CandidatoDetalhe() {
  const { slug = "" } = useParams();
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

  const rows = (hist?.results ?? []).filter(r =>
    r.Candidate && (slugify(r.Candidate.BallotName ?? r.Candidate.FullName) === slug ||
                    slugify(r.Candidate.FullName) === slug),
  );
  const cand = rows.find(r => !r.Province)?.Candidate ?? rows[0]?.Candidate ?? null;
  const national = rows.find(r => !r.Province) ?? null;
  const provincial = rows.filter(r => r.Province).sort((a, b) => (b.Percentage ?? 0) - (a.Percentage ?? 0));

  const label = cand?.BallotName ?? cand?.FullName ?? slug;

  if (status === "loading") {
    return (
      <PageShell kicker="Candidatos" title="A carregar…" crumbs={[{ label: "Candidatos", to: "/candidatos" }, { label: slug }]}>
        <LoadingBlock lines={5} />
      </PageShell>
    );
  }
  if (status === "error") {
    return (
      <PageShell kicker="Candidatos" title="Erro ao carregar" crumbs={[{ label: "Candidatos", to: "/candidatos" }, { label: slug }]}>
        <ErrorState onRetry={() => { setStatus("loading"); setAttempt(a => a + 1); }} />
      </PageShell>
    );
  }
  if (!cand || rows.length === 0) {
    return (
      <PageShell kicker="Candidatos" title="Candidato não encontrado" crumbs={[{ label: "Candidatos", to: "/candidatos" }, { label: slug }]}>
        <EmptyState title="Sem dados carregados"
          message={`Não existe candidatura com o identificador “${slug}” nos resultados carregados (base CNE 2022).`} />
        <div style={{ marginTop: "0.9rem" }}>
          <Link to="/candidatos" className="aei-btn">← Ver todos os candidatos</Link>
        </div>
      </PageShell>
    );
  }

  return (
    <PageShell
      kicker="Candidatos"
      title={label}
      description={cand.FullName !== label ? `Nome completo: ${cand.FullName}` : undefined}
      crumbs={[{ label: "Candidatos", to: "/candidatos" }, { label }]}
      meta={
        <>
          <SourceChip source="CNE — Comissão Nacional Eleitoral" period="eleições gerais de 2022" />
          {cand.Party && (
            <Link to={`/partidos/${slugify(cand.Party.Acronym)}`}
              style={{ fontSize: "0.75rem", color: "var(--aei-accent-text)", fontWeight: 650, textDecoration: "none" }}>
              {cand.Party.Acronym} · {cand.Party.Name} →
            </Link>
          )}
        </>
      }
    >
      <p className="aei-takeaway" style={{ marginTop: 0, marginBottom: "1.1rem", maxWidth: "74ch" }}>
        {label}{cand.Party ? ` (${cand.Party.Acronym})` : ""} registou{" "}
        {national ? `${(national.Percentage ?? 0).toFixed(2)}%` : "—"} na lista nacional de 2022
        {national?.Votes ? ` — ${fmt(national.Votes)} votos` : ""}, com detalhe provincial em {provincial.length} províncias.
      </p>
      <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(180px, 1fr))", gap: "0.8rem", marginBottom: "1rem" }}>
        {[
          { v: national ? `${(national.Percentage ?? 0).toFixed(2)}%` : "—", l: "lista nacional 2022" },
          { v: national?.Votes ? fmt(national.Votes) : "—", l: "votos (lista nacional)" },
          { v: `${provincial.length}`, l: "províncias com resultado" },
          { v: cand.Party?.Acronym ?? "—", l: "partido" },
        ].map(k => (
          <div key={k.l} className="aei-stat">
            <span className="aei-stat-mark" aria-hidden />
            <div className="aei-stat-label">{k.l}</div>
            <div className="aei-stat-value" style={{ fontSize: "clamp(1.5rem, 2.6vw, 1.9rem)", color: "var(--aei-accent-text)" }}>{k.v}</div>
          </div>
        ))}
      </div>

      <section className="aei-panel">
        <header style={{ marginBottom: "0.85rem" }}>
          <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
            Território · 2022
          </div>
          <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>
            Desempenho por província{provincial.length > 0 ? ` · ${provincial.length} registadas` : ""}
          </h2>
        </header>
        {provincial.length === 0 ? (
          <p style={{ color: "var(--aei-muted)", fontSize: "0.85rem" }}>
            Sem dados carregados — sem detalhe provincial para este candidato.
          </p>
        ) : (
          <div className="aei-table-scroll" tabIndex={0} role="region" aria-label="Resultados provinciais do candidato">
            <table className="aei-table">
              <caption className="aei-vh">Resultado de {label} por província, CNE 2022</caption>
              <thead>
                <tr>
                  <th scope="col">Província</th>
                  <th scope="col" className="num">%</th>
                </tr>
              </thead>
              <tbody>
                {provincial.map(r => (
                  <tr key={r.Id}>
                    <td style={{ fontWeight: 600 }}>{r.Province?.Name}</td>
                    <td className="num pct">{(r.Percentage ?? 0).toFixed(1)}%</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <p style={{ fontSize: "0.72rem", color: C.faint, marginTop: "0.7rem" }}>
          Percentagem do candidato por província na divisão do período (CNE 2022). Votos níveis provinciais não são
          publicados por candidato — usa-se a percentagem declarada.
        </p>
      </section>

      <div style={{ marginTop: "0.9rem", display: "flex", gap: "0.6rem", flexWrap: "wrap" }}>
        <Link to="/candidatos" className="aei-btn">← Todos os candidatos</Link>
        <Link to="/resultados" state={{ year: 2022 }} className="aei-btn">Resultados 2022 completos →</Link>
      </div>
    </PageShell>
  );
}
