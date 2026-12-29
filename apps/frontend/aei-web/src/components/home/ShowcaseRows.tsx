import { useNavigate } from "react-router-dom";
import { Chart } from "primereact/chart";
import { Skeleton } from "primereact/skeleton";
import { cssVar, micro, fmt } from "../../theme";
import { Source } from "./Kpis";
import type { Election, Prediction, ResultRow, Pipeline } from "../../data";
import { nationalRows } from "../../data";

function Panel({ children }: { children: React.ReactNode }) {
  return <div className="aei-panel">{children}</div>;
}

function Head({ index, kicker, title, takeaway, right }: {
  index: string; kicker: string; title: string; takeaway?: string; right?: React.ReactNode;
}) {
  return (
    <header className="flex align-items-start justify-content-between gap-2" style={{ marginBottom: "0.2rem" }}>
      <div style={{ flex: 1, minWidth: 0 }}>
        <span className="aei-panel-index" aria-hidden>{index}</span>
        <div style={micro}>{kicker}</div>
        <h3 style={{ fontSize: "1.08rem", margin: "0.3rem 0 0", color: "var(--aei-text)", letterSpacing: "-0.01em" }}>{title}</h3>
        {takeaway && <p className="aei-takeaway">{takeaway}</p>}
      </div>
      {right}
    </header>
  );
}

const link: React.CSSProperties = {
  color: "var(--aei-accent-text)", fontSize: "0.78rem", fontWeight: 650,
  textDecoration: "none", display: "inline-flex", alignItems: "center", gap: "0.3rem",
};

/* ---------- Eleições por ano ---------- */
export function ElectionsRow({ elections, resultsByYear }: {
  elections: Election[] | null; resultsByYear: Record<number, ResultRow[]> | null;
}) {
  const navigate = useNavigate();
  const years = (elections ?? []).filter((e) => e.Year >= 2012).sort((a, b) => b.Year - a.Year).slice(0, 4);

  return (
    <div className="col-12 md:col-6 xl:col-4">
      <Panel>
        <Head index="04" kicker="Ciclo eleitoral" title="Eleições por ano"
          takeaway={years.length > 0
            ? `${years.length} ciclos em destaque — clique num ano para abrir os resultados nacionais.`
            : "Resultados oficiais por ano."} />
        {elections === null && (
          <div className="flex flex-wrap" style={{ gap: "0.7rem" }}>
            {[0, 1, 2, 3].map((i) => <Skeleton key={i} width="120px" height="86px" borderRadius="12px" />)}
          </div>
        )}
        {elections !== null && years.length === 0 && (
          <div style={{ fontSize: "0.85rem", color: "var(--aei-muted)" }}>Sem dados carregados.</div>
        )}
        <div className="flex flex-wrap" style={{ gap: "0.7rem" }}>
          {years.map((e) => {
            const rows = resultsByYear === null ? undefined : resultsByYear[e.Year];
            const nat = rows ? nationalRows(rows) : null;
            const parties = nat ? new Set(nat.map((r) => r.Candidate?.Party?.Acronym).filter(Boolean)).size : 0;
            const note = resultsByYear === null
              ? "A carregar resultados…"
              : nat && nat.length
                ? `${nat.length} candidatos · ${parties} partidos`
                : e.Year > 2022
                  ? "Sem resultados"
                  : "Sem resultados carregados";
            return (
              <button key={e.Id} type="button" className="aei-yearcard" onClick={() => navigate("/resultados", { state: { year: e.Year } })}>
                <div className="flex align-items-center justify-content-between">
                  <span style={{ fontSize: "1.45rem", fontWeight: 760, fontVariantNumeric: "tabular-nums", letterSpacing: "-0.02em" }}>{e.Year}</span>
                  <i className="pi pi-arrow-right" style={{ color: "var(--aei-accent-text)", fontSize: "0.9rem" }} aria-hidden />
                </div>
                <div style={{ fontSize: "0.78rem", color: "var(--aei-muted)", marginTop: "0.15rem", textTransform: "capitalize" }}>
                  {e.Type ?? "eleição"}
                </div>
                <div style={{ fontSize: "0.74rem", color: "var(--aei-faint)", marginTop: "0.45rem", lineHeight: 1.45 }}>
                  {note}
                </div>
              </button>
            );
          })}
        </div>
        <div style={{ flex: 1 }} />
        <Source fonte="API AEI" />
      </Panel>
    </div>
  );
}

/* ---------- Partidos e candidatos + análises ---------- */
export function PartiesRow({ results2022, pipeline }: {
  results2022: ResultRow[] | null; pipeline: Pipeline | null;
}) {
  const navigate = useNavigate();
  const nat = results2022 ? nationalRows(results2022) : null;

  const partyShare = new Map<string, { name: string; pct: number }>();
  for (const r of nat ?? []) {
    const ac = r.Candidate?.Party?.Acronym;
    if (!ac) continue;
    const cur = partyShare.get(ac) ?? { name: r.Candidate!.Party!.Name, pct: 0 };
    cur.pct += r.Percentage ?? 0;
    partyShare.set(ac, cur);
  }
  const parties = [...partyShare.entries()].map(([ac, v]) => ({ ac, ...v })).sort((a, b) => b.pct - a.pct).slice(0, 4);
  const max = parties[0]?.pct || 1;
  const candidates = (nat ?? []).slice(0, 3);

  return (
    <>
      <div className="col-12 md:col-6 xl:col-4">
        <Panel>
          <Head index="05" kicker="Forças políticas" title="Partidos e candidatos"
            takeaway={parties.length > 0
              ? `${parties[0].ac} lidera com ${parties[0].pct.toFixed(1)}% dos votos nacionais (2022).`
              : "Nacionais 2022 · 1.ª volta."} />
          {results2022 === null && <Skeleton height="200px" borderRadius="12px" />}
          {results2022 !== null && parties.length === 0 && (
            <div style={{ fontSize: "0.85rem", color: "var(--aei-muted)" }}>Sem dados carregados.</div>
          )}
          {parties.length > 0 && (
            <ul style={{ listStyle: "none", margin: "0 0 1rem", padding: 0, display: "flex", flexDirection: "column" }}>
              {parties.map((p) => (
                <li key={p.ac} className="aei-rank">
                  <span aria-hidden style={{
                    width: 32, height: 32, borderRadius: 8, flex: "0 0 auto",
                    display: "grid", placeItems: "center", fontSize: "0.6rem", fontWeight: 800,
                    background: "var(--aei-accent-soft)", color: "var(--aei-accent-text)",
                    border: "1px solid var(--aei-border)",
                  }}>{p.ac.slice(0, 4)}</span>
                  <span style={{ flex: 1, minWidth: 0 }}>
                    <span className="flex justify-content-between" style={{ fontSize: "0.82rem" }}>
                      <strong style={{ fontWeight: 650 }}>{p.ac}</strong>
                      <span style={{ fontVariantNumeric: "tabular-nums", color: "var(--aei-muted)" }}>{p.pct.toFixed(1)}%</span>
                    </span>
                    <span style={{ display: "block", height: 4, borderRadius: 99, marginTop: 4, background: "var(--aei-surface-2)", overflow: "hidden" }}>
                      <span style={{ display: "block", height: "100%", width: `${(p.pct / max) * 100}%`, background: cssVar("--aei-blue", "#58a6ff") }} />
                    </span>
                  </span>
                </li>
              ))}
            </ul>
          )}
          <div style={{ ...micro, marginBottom: "0.5rem" }}>Candidatos (2022)</div>
          <div className="flex flex-column" style={{ gap: "0.1rem" }}>
            {candidates.map((r, i) => (
              <div key={i} className="aei-rank" style={{ borderBottom: "1px solid var(--aei-border)", borderRadius: 0 }}>
                <span className="aei-rank-num" style={{ width: "1.5rem" }}>{i + 1}</span>
                <span style={{ flex: 1, minWidth: 0 }}>
                  {r.Candidate?.BallotName ?? r.Candidate?.FullName}
                  {r.Candidate?.Party?.Acronym && (
                    <span style={{ fontSize: "0.66rem", fontWeight: 700, color: "var(--aei-accent-text)", marginLeft: "0.4rem" }}>
                      {r.Candidate.Party.Acronym}
                    </span>
                  )}
                </span>
                <span style={{ fontVariantNumeric: "tabular-nums", color: "var(--aei-muted)" }}>
                  {(r.Percentage ?? 0).toFixed(1)}%
                </span>
              </div>
            ))}
            {results2022 !== null && candidates.length === 0 && (
              <span style={{ fontSize: "0.85rem", color: "var(--aei-muted)" }}>Sem dados carregados.</span>
            )}
          </div>
          <div className="flex" style={{ gap: "1rem", marginTop: "0.9rem" }}>
            <a href="/partidos" style={link} onClick={(e) => { e.preventDefault(); navigate("/partidos"); }}>
              Ver partidos →
            </a>
            <a href="/candidatos" style={link} onClick={(e) => { e.preventDefault(); navigate("/candidatos"); }}>
              Ver candidatos →
            </a>
          </div>
          <div style={{ flex: 1 }} />
          <Source fonte="CNE · 2022" />
        </Panel>
      </div>

      <div className="col-12 md:col-6 xl:col-4">
        <Panel>
          <Head index="06" kicker="Análises" title="Análises e insights"
            takeaway="Sínteses das fontes públicas, com período e limitações declaradas." />
          {pipeline === null ? <Skeleton height="160px" borderRadius="12px" /> : (
            <>
              <div className="flex align-items-baseline gap-2" style={{ marginBottom: "0.8rem" }}>
                <span style={{ fontSize: "2rem", fontWeight: 700, fontVariantNumeric: "tabular-nums" }}>
                  {pipeline.analyses ? fmt(pipeline.analyses) : "—"}
                </span>
                <span style={{ fontSize: "0.82rem", color: "var(--aei-muted)" }}>
                  {pipeline.analyses ? "análises" : "Sem dados carregados"}
                </span>
              </div>
              <ul style={{ margin: 0, padding: 0, listStyle: "none", display: "flex", flexDirection: "column", gap: "0.55rem" }}>
                {[
                  ["pi pi-chart-line", "Séries com fonte e período"],
                  ["pi pi-map", "Comparação entre províncias"],
                  ["pi pi-exclamation-triangle", "Limitações declaradas"],
                ].map(([icon, t]) => (
                  <li key={t} className="flex align-items-start gap-2" style={{ fontSize: "0.82rem", color: "var(--aei-muted)", lineHeight: 1.55 }}>
                    <i className={icon} style={{ color: "var(--aei-accent-text)", marginTop: "0.15rem" }} aria-hidden />
                    {t}
                  </li>
                ))}
              </ul>
              <div style={{ flex: 1 }} />
              <a href="/indicadores" style={{ ...link, marginTop: "1rem" }}
                onClick={(e) => { e.preventDefault(); navigate("/indicadores"); }}>
                Explorar análises →
              </a>
              <Source fonte="API AEI" />
            </>
          )}
        </Panel>
      </div>
    </>
  );
}

/* ---------- Previsões + Notícias + Research Desk ---------- */
export function InsightsRow({ prediction }: { prediction: Prediction | null }) {
  const navigate = useNavigate();
  const muted = cssVar("--aei-muted", "#8b93a1");

  const scenarios = prediction?.scenarios ?? [];
  const palette = [cssVar("--aei-blue", "#58a6ff"), cssVar("--aei-green", "#3fb950"), cssVar("--aei-muted", "#8b93a1")];
  const data = {
    labels: scenarios.map((s) => s.name),
    datasets: [{
      data: scenarios.map((s) => Math.round(s.probability * 100)),
      backgroundColor: palette, borderWidth: 0, hoverOffset: 6,
    }],
  };
  const options = {
    maintainAspectRatio: false, cutout: "68%",
    plugins: { legend: { display: false }, tooltip: { callbacks: { label: (c: { label?: unknown; parsed?: unknown }) => `${c.label}: ${c.parsed}%` } } },
  };
  const leader = prediction?.estimates?.[0];
  const runDate = prediction?.run?.runAt ? new Date(prediction.run.runAt).toLocaleDateString("pt-PT") : null;

  return (
    <>
      <div className="col-12 md:col-6 xl:col-4">
        <Panel>
          <Head index="07" kicker="Modelo aei-attention-v0" title="Previsões · cenários"
            takeaway="Com incerteza declarada — atenção ≠ intenção de voto." />
          {prediction === null && <Skeleton height="220px" borderRadius="12px" />}
          {prediction !== null && scenarios.length === 0 && (
            <div style={{ fontSize: "0.85rem", color: "var(--aei-muted)" }}>Sem dados carregados.</div>
          )}
          {scenarios.length > 0 && (
            <>
              <div style={{ display: "flex", flexDirection: "column", alignItems: "center", gap: "0.9rem" }}>
                <div style={{ width: 168, height: 168, position: "relative", flex: "0 0 auto" }}>
                  <Chart type="doughnut" data={data} options={options} style={{ height: "100%" }} />
                  <div aria-hidden style={{
                    position: "absolute", inset: 0, display: "grid", placeItems: "center",
                    pointerEvents: "none", textAlign: "center",
                  }}>
                    <div>
                      <div style={{ fontSize: "0.9rem", fontWeight: 700 }}>
                        {prediction?.run?.model?.version ? `v${prediction.run.model.version}` : "—"}
                      </div>
                      <div style={{ fontSize: "0.58rem", color: muted, textTransform: "uppercase", letterSpacing: "0.08em" }}>modelo</div>
                    </div>
                  </div>
                </div>
                <ul style={{ listStyle: "none", margin: 0, padding: 0, width: "100%", display: "flex", flexDirection: "column", gap: "0.5rem" }}>
                  {scenarios.map((s, i) => (
                    <li key={s.name} className="flex align-items-center gap-2" style={{ fontSize: "0.8rem" }}>
                      <span aria-hidden style={{ width: 10, height: 10, borderRadius: 3, flex: "0 0 auto", background: palette[i % palette.length] }} />
                      <span style={{ flex: 1, color: "var(--aei-muted)" }}>{s.name}</span>
                      <strong style={{ fontVariantNumeric: "tabular-nums" }}>{Math.round(s.probability * 100)}%</strong>
                    </li>
                  ))}
                </ul>
              </div>
              {leader && (
                <div style={{
                  marginTop: "0.9rem", padding: "0.7rem 0.9rem", borderRadius: 10,
                  background: "var(--aei-surface-2)", border: "1px solid var(--aei-border)",
                  fontSize: "0.8rem", lineHeight: 1.6, color: "var(--aei-muted)",
                }}>
                  <strong style={{ color: "var(--aei-text)" }}>{leader.candidate.ballotName}</strong>{" "}
                  {leader.pointEstimate.toFixed(1)}%{" "}
                  <span style={{ color: "var(--aei-faint)" }}>
                    (intervalo {leader.lowerBound.toFixed(1)}–{leader.upperBound.toFixed(1)}%)
                  </span>
                  <div style={{ fontSize: "0.72rem", color: "var(--aei-faint)", marginTop: "0.2rem" }}>
                    {runDate ? `Run de ${runDate}` : "Incerteza declarada"} · atenção ≠ voto
                  </div>
                </div>
              )}
            </>
          )}
          <div style={{ flex: 1 }} />
          <div className="flex align-items-center justify-content-between flex-wrap" style={{ gap: "0.6rem", marginTop: "0.9rem" }}>
            <a href="/previsoes" style={{ ...link, whiteSpace: "nowrap" }}
              onClick={(e) => { e.preventDefault(); navigate("/previsoes"); }}>
              Ver previsões →
            </a>
            <Source fonte="Modelo AEI" />
          </div>
        </Panel>
      </div>

      <div className="col-12 md:col-6 xl:col-4">
        <Panel>
          <Head index="08" kicker="Atualidade" title="Notícias e comunicados"
            takeaway="Cada item mostra fonte, data e link de origem." />
          <div style={{
            border: "1px dashed var(--aei-border-strong)", borderRadius: 12, padding: "1.2rem 1.1rem",
            background: "var(--aei-surface-2)", flex: 1,
          }}>
            <div style={{ fontSize: "0.9rem", fontWeight: 650, marginBottom: "0.35rem" }}>
              Sem dados carregados
            </div>
            <div style={{ fontSize: "0.8rem", color: "var(--aei-muted)", lineHeight: 1.6 }}>
              Sem itens catalogados. Cada item futuro mostra fonte, data e link.
            </div>
            <div className="flex" style={{ gap: "1rem", marginTop: "0.9rem" }}>
              <a href="/documentos" style={link} onClick={(e) => { e.preventDefault(); navigate("/documentos"); }}>
                Documentos →
              </a>
              <a href="/2027/sinais" style={link} onClick={(e) => { e.preventDefault(); navigate("/2027/sinais"); }}>
                Sinais →
              </a>
            </div>
          </div>
          <Source fonte="API AEI" />
        </Panel>
      </div>

      <div className="col-12 md:col-6 xl:col-4">
        <div style={{
          height: "100%", borderRadius: 14, padding: "1.4rem 1.4rem 1.3rem", color: "#eef1f5",
          background: "var(--aei-hero)", border: "1px solid var(--aei-border)",
          display: "flex", flexDirection: "column", position: "relative", overflow: "hidden",
        }}>
          <span className="aei-panel-index" aria-hidden>09</span>
          <div style={{ flex: 1, display: "flex", flexDirection: "column", justifyContent: "center" }}>
            <div className="aei-kicker" style={{ color: "#e8b93e", fontSize: "0.66rem" }}>
              AI Research Desk
            </div>
            <h3 style={{ fontSize: "1.2rem", margin: "0.55rem 0 0.55rem", lineHeight: 1.3, letterSpacing: "-0.015em", fontWeight: 740 }}>
              Pergunte em linguagem natural. Receba respostas com citação à fonte.
            </h3>
            <p style={{ fontSize: "0.84rem", color: "#b6bcc6", lineHeight: 1.65, margin: 0 }}>
              Respostas sobre história, resultados e metodologia, com citação à fonte. Sem login.
            </p>
          </div>
          <button type="button" className="aei-btn aei-btn-primary" style={{ marginTop: "1.2rem", alignSelf: "flex-start" }}
            onClick={() => navigate("/research")}>
            Abrir Research Desk <i className="pi pi-arrow-right" aria-hidden />
          </button>
          <div style={{ fontSize: "0.68rem", color: "#8b93a1", marginTop: "0.9rem" }}>
            Citação obrigatória · verifique sempre a fonte
          </div>
        </div>
      </div>
    </>
  );
}
