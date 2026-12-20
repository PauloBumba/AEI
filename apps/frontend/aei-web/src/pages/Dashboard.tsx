import { useEffect, useState } from "react";

const API = import.meta.env.VITE_API_URL ?? "http://localhost:5000";

/* ═══ Design system — UniFi dark + acento Angola ═══ */
const C = {
  bg: "#07090d",
  panel: "rgba(255,255,255,0.028)",
  panelHover: "rgba(255,255,255,0.05)",
  border: "rgba(255,255,255,0.07)",
  borderStrong: "rgba(255,255,255,0.12)",
  text: "#eef1f5",
  muted: "#7d8590",
  faint: "#4a515b",
  accent: "#e8b93e",        // dourado Angola
  accentDim: "rgba(232,185,62,0.14)",
  green: "#3fb950",
  red: "#f47067",
  blue: "#58a6ff",
};
const card: React.CSSProperties = {
  background: C.panel, border: `1px solid ${C.border}`, borderRadius: 14,
  padding: "1.1rem 1.3rem", backdropFilter: "blur(8px)",
};
const micro: React.CSSProperties = {
  fontSize: "0.68rem", letterSpacing: "0.12em", textTransform: "uppercase",
  color: C.muted, fontWeight: 600,
};
const th: React.CSSProperties = {
  ...micro, textAlign: "left", padding: "0 0.7rem 0.55rem 0",
  borderBottom: `1px solid ${C.borderStrong}`,
};
const td: React.CSSProperties = {
  padding: "0.55rem 0.7rem 0.55rem 0", borderBottom: `1px solid ${C.border}`,
  fontSize: "0.88rem", verticalAlign: "middle",
};
const table: React.CSSProperties = { borderCollapse: "collapse", width: "100%" };

type Attention = {
  EntityReference: string; PublicationsCount: number;
  TotalEngagement: number; SentimentScore: number | null;
  WindowStart: string;
};
type Prediction = {
  run: { id: number; runAt: string; model?: { name: string; version: string } };
  estimates: { id: number; pointEstimate: number; lowerBound: number; upperBound: number;
               uncertaintyNote: string; candidate?: { fullName: string } }[];
  scenarios: { id: number; name: string; probability: number; assumptions: string }[];
};
type AiProvider = {
  Name: string; Kind: string; Model: string | null; Priority: number;
  Enabled: boolean; MonthlyTokenBudget: number | null; TokensUsedThisMonth: number;
  LastError: string | null; LastUsedAt: string | null;
};
type Pipeline = {
  publications: number; analyses: number; entityLinks: number;
  recentRuns: { id: number; platform: string; status: string; startedAt: string }[];
};
type ElectionResult = {
  Id: number; Percentage: number; Votes: number;
  Candidate?: { FullName: string; Party?: { Name: string } };
  Province?: { Name: string } | null;
};
type Election = { Id: number; Year: number; Type?: string };

const fmt = (n: number) => n.toLocaleString("pt-AO");
const sent = (s: number | null) =>
  s == null ? "—" : `${s > 0 ? "+" : ""}${s.toFixed(2)}`;

function Section({ title, sub, children }: { title: string; sub?: string; children: React.ReactNode }) {
  return (
    <section style={{ marginBottom: "2.2rem" }}>
      <div style={{ display: "flex", alignItems: "baseline", gap: "0.7rem", marginBottom: "0.8rem" }}>
        <h2 style={{ fontSize: "0.78rem", ...micro, color: C.text, margin: 0 }}>{title}</h2>
        {sub && <span style={{ ...micro, color: C.faint }}>{sub}</span>}
      </div>
      {children}
    </section>
  );
}

export default function Dashboard() {
  const [attention, setAttention] = useState<Attention[]>([]);
  const [pipeline, setPipeline] = useState<Pipeline | null>(null);
  const [providers, setProviders] = useState<AiProvider[]>([]);
  const [prediction, setPrediction] = useState<Prediction | null>(null);
  const [elections, setElections] = useState<Election[]>([]);
  const [histYear, setHistYear] = useState(2022);
  const [hist, setHist] = useState<{ election: { Year: number }; results: ElectionResult[] } | null>(null);
  const [err, setErr] = useState("");

  const load = async () => {
    const get = async <T,>(path: string): Promise<T | null> => {
      try { const r = await fetch(`${API}${path}`); return r.ok ? await r.json() : null; }
      catch { return null; }
    };
    const [a, p, r, ai, pr, el] = await Promise.all([
      get<Attention[]>("/api/signals/attention"),
      get<Pipeline>("/api/pipeline/status"),
      get<unknown>("/api/elections/2022/results"),
      get<AiProvider[]>("/api/ai/providers"),
      get<Prediction>("/api/predictions/latest"),
      get<Election[]>("/api/elections"),
    ]);
    if (!a && !p && !r) setErr("API offline — verifique localhost:5000");
    else setErr("");
    setAttention(a ?? []); setPipeline(p); setProviders(ai ?? []); setPrediction(pr);
    setElections(el ?? []);
  };

  // histórico: resultados do ano selecionado (nacional + provincial)
  useEffect(() => {
    (async () => {
      try {
        const r = await fetch(`${API}/api/elections/${histYear}/results`);
        setHist(r.ok ? await r.json() : null);
      } catch { setHist(null); }
    })();
  }, [histYear]);

  useEffect(() => {
    load();
    const t = setInterval(load, 15000);
    return () => clearInterval(t);
  }, []);

  const kpi = (label: string, value: string | number) => (
    <div style={{ ...card, flex: "1 1 140px" }}>
      <div style={micro}>{label}</div>
      <div style={{ fontSize: "1.7rem", fontWeight: 650, marginTop: "0.35rem", letterSpacing: "-0.02em" }}>{value}</div>
    </div>
  );

  return (
    <main style={{
      fontFamily: "'Inter', system-ui, -apple-system, sans-serif",
      background: `radial-gradient(1200px 600px at 80% -10%, ${C.accentDim}, transparent 60%), ${C.bg}`,
      color: C.text, minHeight: "100vh", padding: "0 0 4rem",
    }}>
      {/* Header */}
      <header style={{
        display: "flex", alignItems: "center", justifyContent: "space-between",
        padding: "1.4rem 2.2rem", borderBottom: `1px solid ${C.border}`,
        position: "sticky", top: 0, background: "rgba(7,9,13,0.8)", backdropFilter: "blur(12px)", zIndex: 10,
      }}>
        <div style={{ display: "flex", alignItems: "center", gap: "0.8rem" }}>
          <div style={{
            width: 34, height: 34, borderRadius: 9,
            background: `linear-gradient(135deg, ${C.accent}, #b8860b)`,
            display: "grid", placeItems: "center", fontWeight: 800, fontSize: "0.85rem", color: "#1a1405",
          }}>AE</div>
          <div>
            <div style={{ fontWeight: 700, fontSize: "0.95rem", letterSpacing: "0.01em" }}>Angola Election Intelligence</div>
            <div style={{ ...micro }}>ciclo 2027 · dados com fonte e incerteza</div>
          </div>
        </div>
        <div style={{ display: "flex", gap: "0.5rem", alignItems: "center" }}>
          <span style={{
            ...micro, padding: "0.3rem 0.7rem", borderRadius: 99,
            background: err ? "rgba(244,112,103,0.12)" : "rgba(63,185,80,0.12)",
            color: err ? C.red : C.green, border: `1px solid ${err ? "rgba(244,112,103,0.3)" : "rgba(63,185,80,0.3)"}`,
          }}>{err ? "offline" : "ao vivo"}</span>
          <span style={{ ...micro, color: C.faint }}>atualiza 15s</span>
        </div>
      </header>

      <div style={{ maxWidth: 1180, margin: "0 auto", padding: "1.8rem 2.2rem 0" }}>
        {err && <p style={{ color: C.red }}>{err}</p>}

        {/* KPIs */}
        <div style={{ display: "flex", gap: "0.9rem", flexWrap: "wrap", marginBottom: "2.2rem" }}>
          {kpi("Publicações", pipeline ? fmt(pipeline.publications) : "…")}
          {kpi("Análises IA", pipeline ? fmt(pipeline.analyses) : "…")}
          {kpi("Ligações", pipeline ? fmt(pipeline.entityLinks) : "…")}
          {kpi("Runs", pipeline?.recentRuns.length ?? "…")}
        </div>

        {/* Previsão */}
        {prediction && (
          <Section title="Previsão" sub={`${prediction.run.model?.name} v${prediction.run.model?.version} · run #${prediction.run.id}`}>
            <div style={{ display: "grid", gridTemplateColumns: "1.4fr 1fr", gap: "0.9rem" }}>
              <div style={card}>
                <table style={table}>
                  <thead><tr>{["Candidato", "Estimativa", "Intervalo"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
                  <tbody>{prediction.estimates.map((e, i) => (
                    <tr key={e.id} style={{ background: i === 0 ? C.accentDim : "transparent" }}>
                      <td style={td}>{e.candidate?.fullName}</td>
                      <td style={{ ...td, fontWeight: 700, color: i === 0 ? C.accent : C.text }}>{e.pointEstimate.toFixed(1)}%</td>
                      <td style={{ ...td, color: C.muted }}>[{e.lowerBound.toFixed(1)} – {e.upperBound.toFixed(1)}]</td>
                    </tr>))}
                  </tbody>
                </table>
              </div>
              <div style={card}>
                <div style={micro}>Cenários</div>
                <div style={{ marginTop: "0.7rem" }}>
                  {prediction.scenarios.map(s => (
                    <div key={s.id} style={{ marginBottom: "0.75rem" }}>
                      <div style={{ display: "flex", justifyContent: "space-between", fontSize: "0.85rem", marginBottom: 4 }}>
                        <span>{s.name}</span><strong style={{ color: C.accent }}>{(s.probability * 100).toFixed(0)}%</strong>
                      </div>
                      <div style={{ background: C.border, borderRadius: 99, height: 5, overflow: "hidden" }}>
                        <div style={{ background: `linear-gradient(90deg, ${C.accent}, #f5d67a)`, height: 5, borderRadius: 99, width: `${s.probability * 100}%`, transition: "width 0.6s" }} />
                      </div>
                    </div>))}
                </div>
                <p style={{ color: C.faint, fontSize: "0.72rem", marginTop: "0.9rem", lineHeight: 1.5 }}>
                  Atenção social ≠ intenção de voto. Sem sondagens nem população provincial — incerteza declarada.
                </p>
              </div>
            </div>
          </Section>
        )}

        {/* Sinais de atenção */}
        <Section title="Sinais de atenção" sub="últimos 7 dias · agregado por entidade">
          <div style={card}>
            <table style={table}>
              <thead><tr>{["Entidade", "Publicações", "Engagement", "Sentimento", "Janela"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
              <tbody>{attention.map((a, i) => (
                <tr key={i}>
                  <td style={td}>{a.EntityReference}</td>
                  <td style={td}>{fmt(a.PublicationsCount)}</td>
                  <td style={td}>{fmt(a.TotalEngagement)}</td>
                  <td style={{ ...td, color: (a.SentimentScore ?? 0) >= 0 ? C.green : C.red, fontWeight: 600 }}>{sent(a.SentimentScore)}</td>
                  <td style={{ ...td, color: C.faint }}>{new Date(a.WindowStart).toLocaleString("pt-AO", { day: "2-digit", month: "2-digit", hour: "2-digit" })}</td>
                </tr>))}
              </tbody>
            </table>
          </div>
        </Section>

        {/* Providers IA */}
        <Section title="Inteligência artificial" sub="cadeia de fallback por prioridade">
          <div style={card}>
            <table style={table}>
              <thead><tr>{["#", "Provider", "Tipo", "Modelo", "Tokens/mês", "Estado"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
              <tbody>{providers.map(pr => (
                <tr key={pr.Name}>
                  <td style={{ ...td, color: C.faint }}>{pr.Priority}</td>
                  <td style={{ ...td, fontWeight: 600 }}>{pr.Name}</td>
                  <td style={{ ...td, color: C.muted }}>{pr.Kind}</td>
                  <td style={{ ...td, color: C.muted }}>{pr.Model ?? "—"}</td>
                  <td style={{ ...td, color: C.muted }}>{pr.MonthlyTokenBudget ? fmt(pr.MonthlyTokenBudget) : "∞"}</td>
                  <td style={td}>
                    <span style={{
                      fontSize: "0.72rem", padding: "0.2rem 0.6rem", borderRadius: 99,
                      background: pr.Enabled ? "rgba(63,185,80,0.12)" : C.panel,
                      color: pr.Enabled ? C.green : C.muted,
                      border: `1px solid ${pr.Enabled ? "rgba(63,185,80,0.3)" : C.border}`,
                    }}>{pr.Enabled ? "ativo" : "off"}</span>
                  </td>
                </tr>))}
              </tbody>
            </table>
          </div>
        </Section>

        {/* Pipeline runs */}
        {pipeline?.recentRuns.length ? (
          <Section title="Runs de coleta" sub="CollectionRun — rastreio por correlationId">
            <div style={card}>
              <table style={table}>
                <thead><tr>{["Run", "Plataforma", "Estado", "Início"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
                <tbody>{pipeline.recentRuns.map(r => (
                  <tr key={r.id}>
                    <td style={{ ...td, color: C.faint }}>#{r.id}</td>
                    <td style={td}>{r.platform}</td>
                    <td style={td}>
                      <span style={{ color: r.status === "completed" ? C.green : C.accent, fontSize: "0.8rem" }}>{r.status}</span>
                    </td>
                    <td style={{ ...td, color: C.muted }}>{new Date(r.startedAt).toLocaleString("pt-AO")}</td>
                  </tr>))}
                </tbody>
              </table>
            </div>
          </Section>
        ) : null}

        {/* Histórico eleitoral — dados anteriores + base da previsão */}
        <Section title="Histórico eleitoral" sub="resultados oficiais CNE · base da previsão 2027">
          <div style={{ display: "flex", gap: "0.4rem", marginBottom: "0.8rem", flexWrap: "wrap" }}>
            {elections.map(e => (
              <button key={e.Id} onClick={() => setHistYear(e.Year)} style={{
                ...micro, padding: "0.35rem 0.8rem", borderRadius: 99, cursor: "pointer",
                border: `1px solid ${histYear === e.Year ? C.accent : C.border}`,
                background: histYear === e.Year ? C.accentDim : C.panel,
                color: histYear === e.Year ? C.accent : C.muted,
              }}>{e.Year}</button>
            ))}
          </div>
          {hist && (
            <div style={{ display: "grid", gridTemplateColumns: "1fr 1.2fr", gap: "0.9rem" }}>
              {/* nacional */}
              <div style={card}>
                <div style={micro}>Nacional {hist.election.Year}</div>
                <table style={{ ...table, marginTop: "0.6rem" }}>
                  <tbody>{hist.results.filter(r => !r.Province).sort((a, b) => b.Percentage - a.Percentage).map(r => (
                    <tr key={r.Id}>
                      <td style={td}>{r.Candidate?.FullName?.split(" ").slice(0, 3).join(" ")}</td>
                      <td style={{ ...td, color: C.muted }}>{r.Candidate?.Party?.Name}</td>
                      <td style={{ ...td, fontWeight: 600 }}>{r.Percentage.toFixed(1)}%</td>
                    </tr>))}
                  </tbody>
                </table>
              </div>
              {/* provincial: líder + margem por província */}
              <div style={card}>
                <div style={micro}>Por província {hist.election.Year} · CNE</div>
                <div style={{ maxHeight: 300, overflowY: "auto", marginTop: "0.6rem" }}>
                  {(() => {
                    const byProv = new Map<string, ElectionResult[]>();
                    hist.results.filter(r => r.Province).forEach(r => {
                      const n = r.Province!.Name;
                      byProv.set(n, [...(byProv.get(n) ?? []), r]);
                    });
                    return [...byProv.entries()].sort().map(([prov, rs]) => {
                      const top2 = [...rs].sort((a, b) => b.Percentage - a.Percentage).slice(0, 2);
                      return (
                        <div key={prov} style={{ display: "flex", justifyContent: "space-between", fontSize: "0.8rem", padding: "0.3rem 0", borderBottom: `1px solid ${C.border}` }}>
                          <span style={{ color: C.text }}>{prov}</span>
                          <span style={{ color: C.muted }}>
                            {top2.map((r, i) => (
                              <span key={r.Id} style={{ marginLeft: i ? "0.8rem" : 0, color: i === 0 ? C.accent : C.muted, fontWeight: i === 0 ? 600 : 400 }}>
                                {r.Candidate?.Party?.Name} {r.Percentage.toFixed(0)}%
                              </span>
                            ))}
                          </span>
                        </div>
                      );
                    });
                  })()}
                </div>
              </div>
            </div>
          )}
          {hist && !hist.results.length && (
            <div style={{ ...card, color: C.muted, fontSize: "0.85rem" }}>
              Sem resultados detalhados para {hist.election.Year} — ingestão pendente (CNE).
            </div>
          )}
        </Section>

        <footer style={{ ...micro, textAlign: "center", marginTop: "3rem", color: C.faint }}>
          AEI · saber · medir · prever — com fonte, com incerteza, para todos
        </footer>
      </div>
    </main>
  );
}
