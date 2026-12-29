import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { C, api } from "../theme";
import { slugify } from "../data";
import PageShell from "../components/ui/PageShell";
import { EmptyState, ErrorState, LoadingBlock, PartialNotice, SourceChip } from "../components/ui/States";

type Row = {
  Id: number;
  Province: { Name: string } | null;
  Candidate: {
    Id: number; FullName: string; BallotName?: string | null;
    Party: { Acronym: string; Name: string; FoundedAt?: string | null } | null;
  } | null;
  Percentage: number | null;
  Votes: number | null;
};
type Hist = { election: { Year: number }; results: Row[] };
type Status = "loading" | "ok" | "error";

export default function PartidoDetalhe() {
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

  const target = slug;
  const match = (name: string | null | undefined) => !!name && slugify(name) === target;

  const rows = (hist?.results ?? []).filter(r =>
    match(r.Candidate?.Party?.Acronym) ||
    (!r.Candidate?.Party && match("sem-partido")),
  );
  const party = rows.find(r => r.Candidate?.Party)?.Candidate?.Party ?? null;
  const national = rows.filter(r => !r.Province).sort((a, b) => (b.Percentage ?? 0) - (a.Percentage ?? 0));
  const provincial = rows.filter(r => r.Province).sort((a, b) => (b.Percentage ?? 0) - (a.Percentage ?? 0));
  const nationalPct = national.reduce((s, r) => s + (r.Percentage ?? 0), 0);
  const provNames = new Set(provincial.map(r => r.Province!.Name));
  const best = provincial[0];

  const label = party?.Acronym ?? (match("sem-partido") ? "Sem partido registado" : null);

  if (status === "loading") {
    return (
      <PageShell kicker="Partidos" title="A carregar…" crumbs={[{ label: "Partidos", to: "/partidos" }, { label: slug }]}>
        <LoadingBlock lines={5} />
      </PageShell>
    );
  }
  if (status === "error") {
    return (
      <PageShell kicker="Partidos" title="Erro ao carregar" crumbs={[{ label: "Partidos", to: "/partidos" }, { label: slug }]}>
        <ErrorState onRetry={() => { setStatus("loading"); setAttempt(a => a + 1); }} />
      </PageShell>
    );
  }
  if (!label || rows.length === 0) {
    return (
      <PageShell kicker="Partidos" title="Partido não encontrado" crumbs={[{ label: "Partidos", to: "/partidos" }, { label: slug }]}>
        <EmptyState title="Sem dados carregados"
          message={`Não existe partido registado com o identificador “${slug}” nos resultados carregados (base CNE 2022).`} />
        <div style={{ marginTop: "0.9rem" }}>
          <Link to="/partidos" className="aei-btn">← Ver todos os partidos</Link>
        </div>
      </PageShell>
    );
  }

  return (
    <PageShell
      kicker="Partidos"
      title={label}
      description={party?.Name ?? "Candidatura sem partido registado na API — agregada a partir dos resultados oficiais CNE."}
      crumbs={[{ label: "Partidos", to: "/partidos" }, { label }]}
      meta={
        <>
          <SourceChip source="CNE — Comissão Nacional Eleitoral" period="eleições gerais de 2022" />
          {party?.FoundedAt && (
            <span style={{ fontSize: "0.75rem", color: "var(--aei-faint)" }}>
              fundado em {new Date(party.FoundedAt).getFullYear()}
            </span>
          )}
        </>
      }
      actions={<Link to="/candidatos" className="aei-btn">Candidatos →</Link>}
    >
      <p className="aei-takeaway" style={{ marginTop: 0, marginBottom: "1.1rem", maxWidth: "74ch" }}>
        {label} soma {nationalPct.toFixed(1)}% na lista nacional de 2022, com resultado registado em{" "}
        {provNames.size} províncias{best ? ` — melhor em ${best.Province!.Name} (${(best.Percentage ?? 0).toFixed(1)}%)` : ""}.
      </p>
      <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(180px, 1fr))", gap: "0.8rem", marginBottom: "1rem" }}>
        {[
          { v: `${nationalPct.toFixed(1)}%`, l: "soma nacional 2022" },
          { v: `${national.length}`, l: "candidatura(s) nacional(is)" },
          { v: `${provNames.size}`, l: "províncias com resultado" },
          { v: best ? `${(best.Percentage ?? 0).toFixed(1)}%` : "—", l: best ? `melhor · ${best.Province!.Name}` : "sem detalhe" },
        ].map(k => (
          <div key={k.l} className="aei-stat">
            <span className="aei-stat-mark" aria-hidden />
            <div className="aei-stat-label">{k.l}</div>
            <div className="aei-stat-value" style={{ fontSize: "clamp(1.5rem, 2.6vw, 1.9rem)", color: "var(--aei-accent-text)" }}>{k.v}</div>
          </div>
        ))}
      </div>

      <PartialNotice available={provNames.size} total={18} noun="províncias com resultado no ciclo" />

      <section className="aei-panel">
        <header style={{ marginBottom: "0.85rem" }}>
          <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
            Território · 2022
          </div>
          <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>
            Resultados por província{provincial.length > 0 ? ` · ${provincial.length} registadas` : ""}
          </h2>
        </header>
        {provincial.length === 0 ? (
          <p style={{ color: "var(--aei-muted)", fontSize: "0.85rem" }}>
            Sem dados carregados — sem detalhe provincial para este partido.
          </p>
        ) : (
          <div className="aei-table-scroll" tabIndex={0} role="region" aria-label="Resultados provinciais">
            <table className="aei-table">
              <caption className="aei-vh">Resultado de {label} por província, CNE 2022</caption>
              <thead>
                <tr>
                  <th scope="col">Província</th>
                  <th scope="col">Candidato</th>
                  <th scope="col" className="num">%</th>
                </tr>
              </thead>
              <tbody>
                {provincial.map(r => (
                  <tr key={r.Id}>
                    <td style={{ fontWeight: 600 }}>{r.Province?.Name}</td>
                    <td style={{ color: "var(--aei-muted)" }}>{r.Candidate?.BallotName ?? r.Candidate?.FullName}</td>
                    <td className="num pct">{(r.Percentage ?? 0).toFixed(1)}%</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <p style={{ fontSize: "0.72rem", color: C.faint, marginTop: "0.7rem" }}>
          Percentagem provincial do candidato do partido nessa província (divisão do período). Lista nacional
          separada no quadro de estatísticas acima.
        </p>
      </section>

      <div style={{ marginTop: "0.9rem", display: "flex", gap: "0.6rem", flexWrap: "wrap" }}>
        <Link to="/partidos" className="aei-btn">← Todos os partidos</Link>
        <Link to="/resultados" state={{ year: 2022 }} className="aei-btn">Resultados 2022 completos →</Link>
      </div>
    </PageShell>
  );
}
