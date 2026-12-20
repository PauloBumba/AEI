import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { C, L, card, cardL, micro, microL, pageLight, wrap, fmt, api, today } from "../theme";

type Election = { Id: number; Year: number; Type?: string };
type Province = { Id: number; Code: string; Name: string };
type Platform = { Id: number; Code: string; Name: string; ApiStatus?: string };
type Pipeline = { publications: number };

type Src = { fonte: string };
const Source = ({ fonte, dark = false }: Src & { dark?: boolean }) => (
  <div style={{ fontSize: "0.68rem", marginTop: "0.55rem", color: dark ? C.faint : L.faint }}>
    Fonte: {fonte} · consulta {today()}
  </div>
);

const darkSection: React.CSSProperties = {
  background: C.bg, border: `1px solid ${C.border}`, borderRadius: 16,
  padding: "1.5rem 1.6rem", marginBottom: "2rem",
};

function StatCard({ label, value, note, fonte, dark = true }: {
  label: string; value: string; note: string; fonte?: string; dark?: boolean;
}) {
  const st = dark ? card : cardL;
  const muted = dark ? C.muted : L.muted;
  return (
    <div style={{ ...st, flex: "1 1 190px" }}>
      <div style={dark ? micro : microL}>{label}</div>
      <div style={{
        fontSize: "1.7rem", fontWeight: 650, marginTop: "0.35rem",
        fontVariantNumeric: "tabular-nums", color: value === "—" ? (dark ? C.faint : L.faint) : (dark ? C.text : L.text),
      }}>{value}</div>
      <div style={{ fontSize: "0.75rem", color: muted, marginTop: "0.2rem" }}>{note}</div>
      {fonte && <Source fonte={fonte} dark={dark} />}
    </div>
  );
}

const PLATFORM_STATUS: Record<string, { label: string; color: string }> = {
  available: { label: "Ativa · com dados", color: C.green },
  requires_credentials: { label: "Sem credenciais — em preparação", color: C.accent },
  restricted: { label: "Acesso restrito", color: C.muted },
};

/* Bloco 5 — série demonstrativa (VISUAL_DIRECTION §2, Bloco 5) */
const MONTHS = ["Jan", "Fev", "Mar", "Abr", "Mai"];
const SERIE_A = [15, 28, 24, 42, 38];
const SERIE_B = [22, 18, 35, 31, 45];

function AttentionChart() {
  const W = 660, H = 250, PAD_L = 40, PAD_R = 14, PAD_T = 14, PAD_B = 32;
  const pw = W - PAD_L - PAD_R, ph = H - PAD_T - PAD_B;
  const x = (i: number) => PAD_L + (i * pw) / (MONTHS.length - 1);
  const y = (v: number) => PAD_T + (1 - v / 50) * ph;
  const line = (s: number[]) => s.map((v, i) => `${i === 0 ? "M" : "L"}${x(i).toFixed(1)},${y(v).toFixed(1)}`).join(" ");

  return (
    <div>
      <div style={{ display: "flex", gap: "1.2rem", flexWrap: "wrap", marginBottom: "0.6rem" }}>
        {[["Tema A", C.green], ["Tema B", C.blue]].map(([n, col]) => (
          <span key={n as string} style={{ ...micro, display: "inline-flex", alignItems: "center", gap: "0.4rem" }}>
            <span style={{ width: 10, height: 10, borderRadius: 3, background: col as string, display: "inline-block" }} />
            {n}
          </span>
        ))}
      </div>
      <svg viewBox={`0 0 ${W} ${H}`} width="100%" role="img"
        aria-label="Gráfico de linhas: atenção pública por tema, Jan a Mai — Tema A e Tema B. Dados fictícios."
        style={{ display: "block", maxWidth: 720 }}>
        {[0, 10, 20, 30, 40, 50].map(v => (
          <g key={v}>
            <line x1={PAD_L} x2={W - PAD_R} y1={y(v)} y2={y(v)} stroke={C.border} strokeWidth={1} />
            <text x={PAD_L - 8} y={y(v) + 4} textAnchor="end" fontSize={11} fill={C.faint}>{v}</text>
          </g>
        ))}
        {MONTHS.map((m, i) => (
          <text key={m} x={x(i)} y={H - 10} textAnchor="middle" fontSize={11} fill={C.muted}>{m}</text>
        ))}
        <path d={line(SERIE_A)} fill="none" stroke={C.green} strokeWidth={2.5} strokeLinejoin="round" />
        <path d={line(SERIE_B)} fill="none" stroke={C.blue} strokeWidth={2.5} strokeLinejoin="round" strokeDasharray="6 4" />
        {SERIE_A.map((v, i) => <circle key={`a${i}`} cx={x(i)} cy={y(v)} r={4} fill={C.green} />)}
        {SERIE_B.map((v, i) => <circle key={`b${i}`} cx={x(i)} cy={y(v)} r={4} fill={C.blue} />)}
      </svg>
      <details style={{ marginTop: "0.7rem" }}>
        <summary style={{ ...micro, cursor: "pointer" }}>Ver valores em tabela</summary>
        <table style={{ width: "100%", borderCollapse: "collapse", marginTop: "0.6rem" }}>
          <thead>
            <tr>{["Mês", "Tema A", "Tema B"].map(h => (
              <th key={h} style={{ ...micro, textAlign: "left", padding: "0 0.6rem 0.4rem 0", borderBottom: `1px solid ${C.borderStrong}` }}>{h}</th>
            ))}</tr>
          </thead>
          <tbody>
            {MONTHS.map((m, i) => (
              <tr key={m}>
                <td style={{ padding: "0.4rem 0.6rem 0.4rem 0", borderBottom: `1px solid ${C.border}`, fontSize: "0.85rem" }}>{m}</td>
                <td style={{ padding: "0.4rem 0.6rem", borderBottom: `1px solid ${C.border}`, fontSize: "0.85rem", fontVariantNumeric: "tabular-nums" }}>{SERIE_A[i]}</td>
                <td style={{ padding: "0.4rem 0.6rem", borderBottom: `1px solid ${C.border}`, fontSize: "0.85rem", fontVariantNumeric: "tabular-nums" }}>{SERIE_B[i]}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </details>
    </div>
  );
}

export default function Home() {
  const [elections, setElections] = useState<Election[] | null>(null);
  const [provinces, setProvinces] = useState<Province[] | null>(null);
  const [platforms, setPlatforms] = useState<Platform[] | null>(null);
  const [pipeline, setPipeline] = useState<Pipeline | null>(null);

  useEffect(() => {
    api<Election[]>("/api/elections").then(setElections);
    api<Province[]>("/api/provinces").then(setProvinces);
    api<Platform[]>("/api/social-platforms").then(setPlatforms);
    api<Pipeline>("/api/pipeline/status").then(setPipeline);
  }, []);

  const histElections = (elections ?? []).filter(e => e.Year <= 2022).sort((a, b) => a.Year - b.Year);
  const documentedYears = [1992, 2008, 2012, 2017, 2022];

  return (
    <main style={pageLight}><div style={wrap}>
      {/* Abertura */}
      <section style={{ padding: "1.2rem 0 2rem", maxWidth: 760 }}>
        <div style={microL}>Portal público · sem login · com fonte</div>
        <h1 style={{ fontSize: "clamp(1.6rem, 4vw, 2.3rem)", margin: "0.5rem 0 0.7rem", lineHeight: 1.2 }}>
          Angola sob uma nova perspectiva de dados.
        </h1>
        <p style={{ color: L.muted, fontSize: "0.98rem", lineHeight: 1.7 }}>
          Explore a história eleitoral, acompanhe informações públicas e consulte análises sobre o ambiente
          político-eleitoral angolano.
        </p>
        <div style={{ display: "flex", gap: "0.5rem", flexWrap: "wrap", marginTop: "1.1rem" }}>
          {["Dados históricos", "21 províncias", "Pesquisa pública"].map(c => (
            <span key={c} style={{
              ...microL, background: L.surface, border: `1px solid ${L.border}`,
              borderRadius: 99, padding: "0.4rem 0.8rem", color: L.blue,
            }}>{c}</span>
          ))}
        </div>
      </section>

      {/* Bloco 1 — Indicadores nacionais (painel escuro) */}
      <section style={darkSection} aria-labelledby="b1">
        <div style={{ marginBottom: "1.1rem" }}>
          <div style={micro} id="b1">Bloco 1 · Indicadores nacionais</div>
          <h2 style={{ fontSize: "1.15rem", margin: "0.3rem 0 0", color: C.text }}>Visão nacional</h2>
        </div>
        <div style={{ display: "flex", gap: "0.9rem", flexWrap: "wrap" }}>
          <StatCard label="Eleições documentadas"
            value={elections === null ? "…" : histElections.length ? String(histElections.length) : "—"}
            note={elections === null ? "A carregar…" : histElections.length ? "1992–2022 · base eleitoral" : "Sem dados carregados"}
            fonte="API AEI · base eleitoral" />
          <StatCard label="Províncias disponíveis"
            value={provinces === null ? "…" : provinces.length ? String(provinces.length) : "—"}
            note={provinces === null ? "A carregar…" : provinces.length ? "Lei n.º 14/24" : "Sem dados carregados"}
            fonte="API AEI · divisão territorial" />
          <StatCard label="Fontes monitoradas"
            value="—"
            note="Sem dados carregados" />
          <StatCard label="Conteúdos processados"
            value={pipeline === null ? "…" : pipeline.publications ? fmt(pipeline.publications) : "—"}
            note={pipeline === null ? "A carregar…" : pipeline.publications ? "Publicações coletadas e normalizadas" : "Sem dados carregados"}
            fonte="API AEI · pipeline de ingestão" />
        </div>
      </section>

      {/* Bloco 2 — Histórico eleitoral */}
      <section aria-labelledby="b2" style={{ marginBottom: "2rem" }}>
        <div style={{ marginBottom: "1.1rem" }}>
          <div style={microL} id="b2">Bloco 2 · Histórico eleitoral</div>
          <h2 style={{ fontSize: "1.15rem", margin: "0.3rem 0 0" }}>Eleições de Angola</h2>
          <div style={{ fontSize: "0.82rem", color: L.muted, marginTop: "0.25rem" }}>1992–2022</div>
        </div>
        {elections === null && (
          <div style={{ ...cardL, color: L.muted, fontSize: "0.85rem" }}>A carregar eleições…</div>
        )}
        {elections !== null && histElections.length === 0 && (
          <div style={{ ...cardL, color: L.muted, fontSize: "0.85rem" }}>
            Sem dados carregados — anos documentados: {documentedYears.join(", ")}.
          </div>
        )}
        {histElections.length > 0 && (
          <div style={{ display: "flex", gap: "0.7rem", flexWrap: "wrap" }}>
            {histElections.map(e => (
              <Link key={e.Id} to="/resultados" state={{ year: e.Year }} style={{
                ...cardL, textDecoration: "none", color: L.text, minWidth: 130,
                display: "block", borderColor: L.borderStrong,
              }}>
                <div style={{ fontSize: "1.35rem", fontWeight: 700, fontVariantNumeric: "tabular-nums" }}>{e.Year}</div>
                <div style={{ fontSize: "0.75rem", color: L.muted, marginTop: "0.15rem" }}>
                  {e.Type ?? "eleição"} · consultar →
                </div>
              </Link>
            ))}
          </div>
        )}
      </section>

      {/* Bloco 3 — Inteligência territorial (painel escuro) */}
      <section style={darkSection} aria-labelledby="b3">
        <div style={{ marginBottom: "1.1rem" }}>
          <div style={micro} id="b3">Bloco 3 · Inteligência territorial</div>
          <h2 style={{ fontSize: "1.15rem", margin: "0.3rem 0 0", color: C.text }}>Mapa eleitoral de Angola</h2>
          <div style={{ fontSize: "0.82rem", color: C.muted, marginTop: "0.3rem" }}>
            Selecionar província para abrir seu painel territorial.
          </div>
        </div>
        <div style={{
          border: `1px dashed ${C.borderStrong}`, borderRadius: 12, padding: "1.4rem 1.5rem",
          background: C.panel, marginBottom: "1.1rem",
        }}>
          <div style={micro}>Mapa</div>
          <div style={{ fontSize: "0.9rem", color: C.muted, marginTop: "0.4rem", lineHeight: 1.6 }}>
            Visualização geográfica em preparação — geometria pendente de fonte e licença validadas
            (decisão P5 em aberto). Enquanto isso, navegue pelas províncias abaixo.
          </div>
        </div>
        {provinces === null && <div style={{ color: C.faint, fontSize: "0.85rem" }}>A carregar províncias…</div>}
        {provinces !== null && provinces.length === 0 && (
          <div style={{ color: C.faint, fontSize: "0.85rem" }}>Sem dados carregados.</div>
        )}
        {provinces && provinces.length > 0 && (
          <div style={{ display: "flex", gap: "0.5rem", flexWrap: "wrap" }}>
            {provinces.map(p => (
              <Link key={p.Id} to="/geografia" style={{
                ...micro, textDecoration: "none", color: C.text, background: C.panel,
                border: `1px solid ${C.border}`, borderRadius: 99, padding: "0.42rem 0.85rem",
              }}>{p.Name}</Link>
            ))}
          </div>
        )}
        <Source fonte="API AEI · 21 províncias (Lei n.º 14/24)" dark />
      </section>

      {/* Bloco 4 — Monitoramento digital */}
      <section aria-labelledby="b4" style={{ marginBottom: "2rem" }}>
        <div style={{ marginBottom: "1.1rem" }}>
          <div style={microL} id="b4">Bloco 4 · Monitoramento digital</div>
          <h2 style={{ fontSize: "1.15rem", margin: "0.3rem 0 0" }}>Redes sociais</h2>
          <div style={{ fontSize: "0.82rem", color: L.muted, marginTop: "0.25rem" }}>
            Publicações, assuntos e métricas públicas por plataforma.
          </div>
        </div>
        <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit,minmax(220px,1fr))", gap: "0.9rem" }}>
          {(platforms ?? []).map(p => {
            const st = PLATFORM_STATUS[p.ApiStatus ?? ""] ?? { label: "Estado por confirmar", color: L.faint };
            return (
              <Link key={p.Id} to="/2027/sinais" style={{ ...cardL, textDecoration: "none", color: L.text, display: "block" }}>
                <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: "0.5rem" }}>
                  <div style={{ fontWeight: 650, fontSize: "0.95rem" }}>{p.Name}</div>
                  <span style={{ width: 9, height: 9, borderRadius: 99, background: st.color, flexShrink: 0 }} aria-hidden />
                </div>
                <div style={{ fontSize: "0.78rem", color: L.muted, marginTop: "0.35rem", lineHeight: 1.5 }}>
                  Publicações, assuntos e métricas públicas
                </div>
                <div style={{ fontSize: "0.72rem", color: st.color, marginTop: "0.5rem", fontWeight: 600 }}>{st.label}</div>
              </Link>
            );
          })}
          {platforms !== null && platforms.length === 0 && (
            <div style={{ ...cardL, color: L.muted, fontSize: "0.85rem" }}>Sem dados carregados.</div>
          )}
          {platforms === null && <div style={{ ...cardL, color: L.muted, fontSize: "0.85rem" }}>A carregar plataformas…</div>}
        </div>
        <div style={{ fontSize: "0.72rem", color: L.faint, marginTop: "0.7rem" }}>
          Métricas de atenção pública não representam a população e não são intenção de voto ·
          indisponibilidade de uma plataforma não afeta o resto do portal.
        </div>
      </section>

      {/* Bloco 5 — Análises (painel escuro) */}
      <section style={darkSection} aria-labelledby="b5">
        <div style={{ display: "flex", justifyContent: "space-between", gap: "1rem", flexWrap: "wrap", marginBottom: "0.8rem" }}>
          <div>
            <div style={micro} id="b5">Bloco 5 · Análises</div>
            <h2 style={{ fontSize: "1.15rem", margin: "0.3rem 0 0", color: C.text }}>Temas e atenção pública</h2>
            <div style={{ fontSize: "0.82rem", color: C.muted, marginTop: "0.3rem" }}>
              Gráficos temporais, comparação de assuntos e evolução de indicadores.
            </div>
          </div>
          <div style={{
            alignSelf: "flex-start", background: "rgba(201,162,39,0.12)", color: C.accent,
            border: `1px dashed ${C.accent}`, borderRadius: 8, padding: "0.45rem 0.75rem",
            fontSize: "0.72rem", fontWeight: 600, maxWidth: 320,
          }} role="note">
            Dados fictícios apenas para ilustrar o componente.
          </div>
        </div>
        <AttentionChart />
        <Source fonte="demonstração do componente (não é dado real)" dark />
      </section>

      {/* Bloco 6 — Pesquisa e relatórios */}
      <section aria-labelledby="b6">
        <div style={{ marginBottom: "1.1rem" }}>
          <div style={microL} id="b6">Bloco 6 · Pesquisa e relatórios</div>
          <h2 style={{ fontSize: "1.15rem", margin: "0.3rem 0 0" }}>Explore o conhecimento eleitoral</h2>
          <div style={{ fontSize: "0.82rem", color: L.muted, marginTop: "0.25rem" }}>
            Acesso a análises, documentos, fontes, metodologia e relatórios públicos.
          </div>
        </div>
        <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit,minmax(220px,1fr))", gap: "0.9rem" }}>
          {[
            ["Research Desk", "/research", "Perguntas em linguagem natural com citações"],
            ["Documentos e relatórios", "/documentos", "Biblioteca pública com pesquisa e fonte"],
            ["Fontes", "/fontes", "Origem, cobertura e limitações de cada fonte"],
            ["Metodologia", "/metodologia", "Como os indicadores e estimativas são calculados"],
          ].map(([t, to, d]) => (
            <Link key={to} to={to} style={{ ...cardL, textDecoration: "none", color: L.text, display: "block" }}>
              <div style={{ fontWeight: 650, fontSize: "0.95rem" }}>{t}</div>
              <div style={{ color: L.muted, fontSize: "0.78rem", marginTop: "0.3rem", lineHeight: 1.5 }}>{d}</div>
            </Link>
          ))}
        </div>
      </section>
    </div></main>
  );
}
