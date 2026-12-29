import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { C, L, fmt, api } from "../theme";
import PageShell from "../components/ui/PageShell";
import { ErrorState, SkeletonLines, SourceChip } from "../components/ui/States";
type Prediction = { run: { id: number; model?: { name: string; version: string } }; estimates: { id: number; pointEstimate: number; candidate?: { fullName: string } }[] };
type Pipeline = { publications: number; analyses: number; entityLinks: number };
type Attention = { EntityReference: string; PublicationsCount: number; TotalEngagement: number; SentimentScore: number | null };

type BlockState<T> = { status: "loading" | "ok" | "error"; data: T | null };

function useApiBlock<T>(path: string): BlockState<T> & { reload: () => void } {
  const [state, setState] = useState<BlockState<T>>({ status: "loading", data: null });
  const [attempt, setAttempt] = useState(0);
  useEffect(() => {
    let alive = true;
    api<T>(path).then(d => {
      if (!alive) return;
      setState({ status: d ? "ok" : "error", data: d });
    });
    return () => { alive = false; };
  }, [path, attempt]);
  const reload = () => {
    setState(s => ({ ...s, status: "loading" }));
    setAttempt(a => a + 1);
  };
  return { ...state, reload };
}

export default function Ciclo2027() {
  const pr = useApiBlock<Prediction>("/api/predictions/latest");
  const p = useApiBlock<Pipeline>("/api/pipeline/status");
  const att = useApiBlock<Attention[]>("/api/signals/attention");

  const micro = {
    fontSize: "0.66rem", letterSpacing: "0.12em", textTransform: "uppercase" as const,
    color: "var(--aei-muted)", fontWeight: 600,
  };

  const block = (
    t: string,
    body: React.ReactNode,
    state: "loading" | "ok" | "error",
    onRetry: () => void,
    to?: string,
    empty?: string,
  ) => (
    <section className="aei-panel">
      <header style={{ display: "flex", justifyContent: "space-between", alignItems: "baseline", marginBottom: "0.75rem" }}>
        <div>
          <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
            Ciclo 2027
          </div>
          <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>{t}</h2>
        </div>
        {to && (
          <Link to={to} style={{ fontSize: "0.7rem", fontWeight: 700, letterSpacing: "0.08em", textTransform: "uppercase", color: C.accent, textDecoration: "none", minHeight: 32, display: "inline-flex", alignItems: "center" }}>
            ver página →
          </Link>
        )}
      </header>
      <div>
        {state === "loading" && <SkeletonLines lines={3} />}
        {state === "error" && <ErrorState message="Fonte indisponível neste momento." onRetry={onRetry} />}
        {state === "ok" && (empty ? <p style={{ color: L.muted, fontSize: "0.82rem", margin: 0 }}>{empty}</p> : body)}
      </div>
    </section>
  );

  const attList = (att.data ?? []).slice(0, 5);

  return (
    <PageShell
      kicker="Central de acompanhamento"
      title="Eleições Gerais 2027"
      description="Ciclo em curso: registo eleitoral até mar/2027 · votação prevista 2ª quinzena de agosto (a confirmar por convocação oficial)."
      meta={<SourceChip source="Pipeline AEI · modelo aei-attention · CNE" period="ciclo 2027" />}
      actions={
        <Link to="/2027/sinais" className="aei-btn aei-btn-primary">
          <i className="pi pi-radio" aria-hidden /> Sinais ao vivo
        </Link>
      }
    >
      <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: "0.9rem" }}>
        {block("Estado do pipeline", p.data ? (
          <div style={{ display: "flex", gap: "1.4rem" }}>
            {[["Publicações", p.data.publications], ["Análises IA", p.data.analyses], ["Ligações", p.data.entityLinks]].map(([l, v]) => (
              <div key={l as string}>
                <div style={{ fontSize: "1.3rem", fontWeight: 700, fontVariantNumeric: "tabular-nums" }}>{fmt(v as number)}</div>
                <div style={{ ...micro, color: C.faint }}>{l}</div>
              </div>
            ))}
          </div>
        ) : null, p.status, p.reload, "/2027/sinais", "Sem dados carregados — pipeline ainda sem execuções.")}

        {block("Previsão atual", pr.data && pr.data.estimates.length ? (
          <div>
            {pr.data.estimates.slice(0, 3).map(e => (
              <div key={e.id} style={{ display: "flex", justifyContent: "space-between", fontSize: "0.85rem", padding: "0.2rem 0" }}>
                <span>{e.candidate?.fullName}</span>
                <strong style={{ color: C.accent }}>{e.pointEstimate.toFixed(1)}%</strong>
              </div>
            ))}
            <p style={{ fontSize: "0.7rem", color: C.faint, marginTop: "0.4rem" }}>
              Estimativa do AEI — ver metodologia e incerteza.
            </p>
          </div>
        ) : null, pr.status, pr.reload, "/2027/previsoes", "Sem estimativas carregadas — nova run pendente.")}

        {block("Atenção — top entidades", attList.length ? (
          <div>
            {attList.map((a, i) => (
              <div key={i} style={{ display: "flex", justifyContent: "space-between", fontSize: "0.8rem", padding: "0.22rem 0", borderBottom: `1px solid ${C.border}` }}>
                <span>{a.EntityReference}</span>
                <span style={{ color: C.muted }}>{fmt(a.PublicationsCount)} pubs · eng {fmt(a.TotalEngagement)}</span>
              </div>
            ))}
            <p style={{ fontSize: "0.7rem", color: C.faint, marginTop: "0.5rem" }}>
              Indicador de atenção — não é intenção de voto.
            </p>
          </div>
        ) : null, att.status, att.reload, "/2027/sinais", "Sem dados carregados — coleta em curso.")}

        <section className="aei-panel">
          <header style={{ marginBottom: "0.7rem" }}>
            <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
              Roadmap
            </div>
            <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>Em preparação</h2>
          </header>
          <ul style={{ color: L.muted, fontSize: "0.82rem", paddingLeft: "1.1rem", lineHeight: 1.9, margin: 0 }}>
            <li>Candidatos e estados de candidatura</li>
            <li>Programas e propostas documentadas</li>
            <li>Resultados provisórios (dia da votação)</li>
            <li>Territórios e inteligência geográfica</li>
          </ul>
        </section>
      </div>
    </PageShell>
  );
}
