import { useEffect, useState } from "react";
import { C, api } from "../theme";
import PageShell from "../components/ui/PageShell";
import { EmptyState, ErrorState, LoadingBlock, PartialNotice, SourceChip } from "../components/ui/States";

type PollResult = { Id: number; Percentage: number; MarginOfError: number | null; candidate?: string | null };
type Poll = {
  Id: number; Pollster: string; FieldworkStart: string; FieldworkEnd: string;
  SampleSize: number; Methodology: string | null; SourceReference: string | null;
  results: PollResult[];
};
type Status = "loading" | "ok" | "error";

export default function Pesquisas() {
  const [polls, setPolls] = useState<Poll[]>([]);
  const [status, setStatus] = useState<Status>("loading");
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let alive = true;
    api<Poll[]>("/api/polls").then(p => {
      if (!alive) return;
      setPolls(p ?? []);
      setStatus(p ? "ok" : "error");
    });
    return () => { alive = false; };
  }, [attempt]);

  const latest = polls.length > 0 ? [...polls].sort((a, b) => +new Date(b.FieldworkEnd) - +new Date(a.FieldworkEnd))[0] : null;
  const latestTop = latest && latest.results.length > 0
    ? [...latest.results].sort((a, b) => b.Percentage - a.Percentage)[0]
    : null;

  return (
    <PageShell
      kicker="Pesquisas e indicadores"
      title="Sondagens com metodologia e origem"
      description="Âncora de calibração das previsões. Pesquisas voluntárias não são apresentadas como representativas."
      meta={<SourceChip source="Instituições de inquérito citadas" period="arquivo de campo" none={polls.length === 0} />}
    >
      {status === "loading" && <LoadingBlock label="A carregar sondagens…" lines={4} />}
      {status === "error" && (
        <ErrorState message="Não foi possível carregar o registo de sondagens." onRetry={() => { setStatus("loading"); setAttempt(a => a + 1); }} />
      )}

      {status === "ok" && polls.length === 0 && (
        <EmptyState
          title="Sem dados carregados"
          message="Ainda não há sondagens registadas no catálogo — o catálogo de fontes alimenta esta página."
        />
      )}

      {status === "ok" && polls.length > 0 && (
        <>
          {latest && latestTop && (
            <p className="aei-takeaway" style={{ marginTop: 0, marginBottom: "1.1rem", maxWidth: "74ch" }}>
              Campo mais recente: {latest.Pollster} ({new Date(latest.FieldworkStart).toLocaleDateString("pt-AO")}–{new Date(latest.FieldworkEnd).toLocaleDateString("pt-AO")},
              {" "}{latest.SampleSize} entrevistas) — {latestTop.candidate ?? "—"} em {Number(latestTop.Percentage).toFixed(1)}%.
              Sondagem ≠ resultado.
            </p>
          )}
          <PartialNotice available={polls.filter(p => p.results.length > 0).length} total={polls.length} noun="sondagens" />
          {polls.map(poll => (
            <section key={poll.Id} className="aei-panel" style={{ marginBottom: "0.9rem" }}>
              <header style={{ display: "flex", justifyContent: "space-between", alignItems: "baseline", flexWrap: "wrap", gap: "0.5rem", marginBottom: "0.35rem" }}>
                <div>
                  <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                    Inquérito · campo {new Date(poll.FieldworkStart).toLocaleDateString("pt-AO")} → {new Date(poll.FieldworkEnd).toLocaleDateString("pt-AO")}
                  </div>
                  <h2 style={{ fontSize: "1.05rem", fontWeight: 720, letterSpacing: "-0.01em", margin: "0.3rem 0 0" }}>
                    {poll.Pollster}
                  </h2>
                </div>
                <span style={{ fontSize: "0.7rem", fontWeight: 700, letterSpacing: "0.1em", textTransform: "uppercase", color: "var(--aei-muted)" }}>
                  {poll.SampleSize} entrevistas
                </span>
              </header>
              <div style={{ color: C.faint, fontSize: "0.74rem", marginBottom: "0.6rem" }}>
                {poll.Methodology ?? "metodologia não especificada"} · fonte: {poll.SourceReference ?? "—"}
              </div>

              {poll.results.length === 0 ? (
                <p style={{ color: "var(--aei-muted)", fontSize: "0.82rem" }}>
                  Sem dados carregados — resultados desta sondagem ainda não foram ingestados.
                </p>
              ) : (
                <div className="aei-table-scroll" tabIndex={0} role="region" aria-label={`Resultados da sondagem ${poll.Pollster}`}>
                  <table className="aei-table">
                    <caption className="aei-vh">Resultados da sondagem de {poll.Pollster}</caption>
                    <thead>
                      <tr>
                        <th scope="col">Candidato</th>
                        <th scope="col" className="num">%</th>
                        <th scope="col" className="num">Margem de erro</th>
                      </tr>
                    </thead>
                    <tbody>{[...poll.results].sort((a, b) => b.Percentage - a.Percentage).map((r, i) => (
                      <tr key={r.Id}>
                        <td style={{ fontWeight: i === 0 ? 700 : 500 }}>{r.candidate}</td>
                        <td className="num pct">{Number(r.Percentage).toFixed(1)}%</td>
                        <td className="num" style={{ color: C.muted }}>{r.MarginOfError != null ? `±${Number(r.MarginOfError).toFixed(1)}pp` : "—"}</td>
                      </tr>))}
                    </tbody>
                  </table>
                </div>
              )}
              <p className="aei-source" style={{ marginTop: "0.7rem" }}>
                {poll.SourceReference ?? "fonte não declarada"} · campo {new Date(poll.FieldworkEnd).toLocaleDateString("pt-AO")}
              </p>
            </section>
          ))}
          <p className="aei-source" style={{ marginTop: "0.3rem" }}>
            Sondagens ≠ resultados. Margem de erro declarada pela instituição; amostras não probabilísticas
            são sinalizadas na metodologia de cada inquérito.
          </p>
        </>
      )}
    </PageShell>
  );
}
