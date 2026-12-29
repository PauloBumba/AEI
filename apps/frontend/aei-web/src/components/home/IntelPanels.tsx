import { useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { Chart } from "primereact/chart";
import { Skeleton } from "primereact/skeleton";
import { Tag } from "primereact/tag";
import { cssVar, micro, fmt } from "../../theme";
import { Source } from "./Kpis";
import MapaAngola from "../MapaAngola";
import type { Attention, Platform, Province, ResultRow } from "../../data";

function Head({ index, kicker, title, takeaway }: {
  index: string; kicker: string; title: string; takeaway?: string;
}) {
  return (
    <header style={{ marginBottom: "0.2rem" }}>
      <span className="aei-panel-index" aria-hidden>{index}</span>
      <div style={micro}>{kicker}</div>
      <h3 style={{ fontSize: "1.08rem", margin: "0.3rem 0 0", color: "var(--aei-text)", letterSpacing: "-0.01em" }}>{title}</h3>
      {takeaway && <p className="aei-takeaway">{takeaway}</p>}
    </header>
  );
}

export type HistPoint = {
  year: number;
  first: { name: string; pct: number } | null;
  second: { name: string; pct: number } | null;
};

/* ---------- Bloco · Histórico ---------- */
export function HistoryPanel({ hist, years, onYear }: {
  hist: HistPoint[] | null; years: number[]; onYear: (y: number) => void;
}) {
  const muted = cssVar("--aei-muted", "#8b93a1");
  const grid = cssVar("--aei-grid-line", "rgba(255,255,255,0.06)");
  const blue = cssVar("--aei-blue", "#58a6ff");
  const green = cssVar("--aei-green", "#3fb950");

  const byYear = new Map((hist ?? []).map((h) => [h.year, h]));
  const missing = years.filter((y) => !byYear.has(y));
  const firsts = (hist ?? []).flatMap((h) => (h.first ? [h.first.pct] : []));
  const takeaway = firsts.length > 1
    ? `O 1.º lugar nacional variou entre ${Math.min(...firsts).toFixed(1)}% e ${Math.max(...firsts).toFixed(1)}% dos votos.`
    : undefined;

  const valueLabels = {
    id: "valueLabels",
    afterDatasetsDraw(chart: { ctx: CanvasRenderingContext2D; data: { datasets: { data: (number | null)[] }[] }; getDatasetMeta: (i: number) => { data: { x: number; y: number }[] } }) {
      const { ctx } = chart;
      chart.data.datasets.forEach((ds, di) => {
        chart.getDatasetMeta(di).data.forEach((bar, i) => {
          const v = ds.data[i];
          if (v == null) return;
          ctx.save();
          ctx.fillStyle = muted;
          ctx.font = "600 10px Inter, sans-serif";
          ctx.textAlign = "center";
          ctx.fillText(`${v.toFixed(1)}%`, bar.x, bar.y - 7);
          ctx.restore();
        });
      });
    },
  };

  const data = {
    labels: years.map(String),
    datasets: [
      {
        label: "1.º lugar (% dos votos)", data: years.map((y) => byYear.get(y)?.first?.pct ?? null),
        backgroundColor: blue, borderRadius: 6, barPercentage: 0.65, categoryPercentage: 0.7,
      },
      {
        label: "2.º lugar (% dos votos)", data: years.map((y) => byYear.get(y)?.second?.pct ?? null),
        backgroundColor: green, borderRadius: 6, barPercentage: 0.65, categoryPercentage: 0.7,
      },
    ],
  };
  const options = {
    maintainAspectRatio: false,
    plugins: { legend: { labels: { color: muted, usePointStyle: true, boxWidth: 8, font: { size: 11 } } } },
    scales: {
      x: { ticks: { color: muted }, grid: { display: false } },
      y: { min: 0, max: 60, ticks: { color: muted, callback: (v: unknown) => `${v}%` }, grid: { color: grid } },
    },
  };

  return (
    <div className="col-12 md:col-6 xl:col-5">
      <div className="aei-panel">
        <Head index="01" kicker="Histórico eleitoral" title="Eleições de Angola"
          takeaway={takeaway} />
        {!takeaway && <div style={{ fontSize: "0.8rem", color: "var(--aei-muted)", margin: "0.5rem 0 0.9rem" }}>
          1.º e 2.º lugares — % dos votos nacionais.
        </div>}
        {hist === null && <Skeleton height="190px" borderRadius="12px" />}
        {hist !== null && years.length === 0 && (
          <div style={{ fontSize: "0.85rem", color: "var(--aei-muted)" }}>Sem dados carregados.</div>
        )}
        {hist !== null && years.length > 0 && (
          <>
            <div style={{ height: 180 }}>
              <Chart type="bar" data={data} options={options} plugins={[valueLabels]} style={{ height: "100%" }} />
            </div>
            {missing.length > 0 && (
              <div style={{ fontSize: "0.74rem", color: "var(--aei-faint)", marginTop: "0.6rem", lineHeight: 1.55 }}>
                <i className="pi pi-info-circle" style={{ marginRight: "0.35rem" }} aria-hidden />
                Detalhe por ano: {years.filter((y) => !missing.includes(y)).join(", ")} · sem dados: {missing.join(", ")}.
              </div>
            )}
            <div className="flex flex-wrap" style={{ gap: "0.45rem", marginTop: "0.85rem" }}>
              {years.map((y) => (
                <button key={y} type="button" className="aei-chip" onClick={() => onYear(y)}>
                  {y}
                </button>
              ))}
            </div>
          </>
        )}
        <div style={{ flex: 1 }} />
        <Source fonte="CNE" />
      </div>
    </div>
  );
}

/* ---------- Bloco · Território ---------- */
export type ProvWinner = { code: string; name: string; candidate: string; party: string | null; pct: number };

export function TerritoryPanel({ provinces, winners, loading }: {
  provinces: Province[] | null;
  winners: ProvWinner[] | null;
  loading: boolean;
}) {
  const navigate = useNavigate();
  const top = (winners ?? []).slice(0, 6);
  const avg = winners && winners.length
    ? winners.reduce((s, w) => s + w.pct, 0) / winners.length
    : null;

  return (
    <div className="col-12 md:col-6 xl:col-4">
      <div className="aei-panel">
        <Head index="02" kicker="Inteligência territorial" title="Mapa eleitoral de Angola"
          takeaway={avg != null
            ? `1.º lugar por província — média de ${avg.toFixed(1)}% dos votos (2022).`
            : "1.º lugar por província — % dos votos, 2022."} />
        <div style={{
          border: "1px solid var(--aei-border)", borderRadius: 12, padding: "0.6rem 0.6rem 0.3rem",
          background: "var(--aei-surface-2)", marginBottom: "0.9rem",
        }}>
          <div style={{ ...micro, marginBottom: "0.3rem", paddingLeft: "0.3rem" }}>
            <i className="pi pi-map" style={{ marginRight: "0.4rem" }} aria-hidden />
            Mapa · divisão de 2021 (18 regiões)
          </div>
          <MapaAngola
            compact
            selected={null}
            onSelect={(name) => { if (name) navigate("/geografia", { state: { select: name } }); }}
          />
          <button type="button" className="aei-btn" style={{ width: "100%", marginTop: "0.45rem" }}
            onClick={() => navigate("/geografia")}>
            Abrir mapa completo →
          </button>
        </div>

        <div style={{ ...micro, marginBottom: "0.5rem" }}>Vencedor por província (%)</div>
        {loading && (
          <div className="flex flex-column" style={{ gap: "0.55rem" }}>
            {[0, 1, 2, 3].map((i) => <Skeleton key={i} height="26px" borderRadius="8px" />)}
          </div>
        )}
        {!loading && top.length === 0 && (
          <div style={{ fontSize: "0.85rem", color: "var(--aei-muted)" }}>Sem dados carregados.</div>
        )}
        <ol style={{ listStyle: "none", margin: 0, padding: 0, display: "flex", flexDirection: "column" }}>
          {top.map((p, i) => (
            <li key={p.code}>
              <button type="button" className="aei-rank" onClick={() => navigate("/geografia")} style={{
                width: "100%", background: "transparent", border: 0, cursor: "pointer",
                display: "grid", gridTemplateColumns: "1.4rem 1fr auto", gap: "0.6rem",
                alignItems: "center", textAlign: "left", color: "var(--aei-text)", fontFamily: "inherit",
              }}>
                <span className="aei-rank-num">{i + 1}</span>
                <span>
                  <span style={{ fontSize: "0.85rem", fontWeight: 600 }}>
                    {p.name}
                    {p.party && (
                      <span style={{ fontSize: "0.66rem", fontWeight: 700, color: "var(--aei-accent-text)", marginLeft: "0.4rem" }}>
                        {p.party}
                      </span>
                    )}
                  </span>
                  <span style={{
                    display: "block", height: 4, borderRadius: 99, marginTop: 4,
                    background: "var(--aei-surface-2)", overflow: "hidden",
                  }}>
                    <span style={{
                      display: "block", height: "100%", borderRadius: 99,
                      width: `${Math.max(4, p.pct)}%`,
                      background: cssVar("--aei-blue", "#58a6ff"),
                    }} />
                  </span>
                </span>
                <span style={{ fontSize: "0.82rem", fontVariantNumeric: "tabular-nums", color: "var(--aei-muted)" }}>
                  {p.pct.toFixed(1)}%
                </span>
              </button>
            </li>
          ))}
        </ol>
        {!loading && (provinces?.length ?? 0) > 0 && (
          <div style={{ fontSize: "0.72rem", color: "var(--aei-faint)", marginTop: "0.7rem" }}>
            {provinces!.length} províncias · clique numa província
          </div>
        )}
        <div style={{ flex: 1 }} />
        <Source fonte="CNE · 2022" />
      </div>
    </div>
  );
}

/* ---------- Bloco · Redes sociais ---------- */
const PLATFORM_ICON: Record<string, string> = {
  facebook: "pi pi-facebook", youtube: "pi pi-youtube",
  x: "pi pi-twitter", tiktok: "pi pi-hashtag",
};
const PLATFORM_STATUS: Record<string, { label: string; severity: "success" | "warning" | "secondary" | "info" }> = {
  available: { label: "Ativa · com dados", severity: "success" },
  requires_credentials: { label: "Sem credenciais — em preparação", severity: "warning" },
  restricted: { label: "Acesso restrito", severity: "secondary" },
};

export function SocialPanel({ attention, platforms }: { attention: Attention[] | null; platforms: Platform[] | null }) {
  const [tab, setTab] = useState("geral");
  const navigate = useNavigate();
  const muted = cssVar("--aei-muted", "#8b93a1");
  const grid = cssVar("--aei-grid-line", "rgba(255,255,255,0.06)");
  const blue = cssVar("--aei-blue", "#58a6ff");

  const topEntities = useMemo(() => {
    const map = new Map<string, { name: string; pubs: number; eng: number }>();
    for (const a of attention ?? []) {
      const key = a.EntityReference?.trim().toLowerCase();
      if (!key) continue;
      const cur = map.get(key) ?? { name: a.EntityReference, pubs: 0, eng: 0 };
      cur.pubs += a.PublicationsCount ?? 0;
      cur.eng += a.TotalEngagement ?? 0;
      map.set(key, cur);
    }
    return [...map.values()].sort((a, b) => b.pubs - a.pubs).slice(0, 5);
  }, [attention]);

  const totals = useMemo(() => ({
    pubs: (attention ?? []).reduce((s, a) => s + (a.PublicationsCount ?? 0), 0),
    eng: (attention ?? []).reduce((s, a) => s + (a.TotalEngagement ?? 0), 0),
    window: (attention ?? [])[0]?.WindowStart ?? null,
    entities: new Set((attention ?? []).map((a) => a.EntityReference?.toLowerCase()).filter(Boolean)).size,
  }), [attention]);

  const data = {
    labels: topEntities.map((e) => e.name),
    datasets: [{
      label: "Publicações na janela", data: topEntities.map((e) => e.pubs),
      backgroundColor: blue, borderRadius: 6, barPercentage: 0.7,
    }],
  };
  const options = {
    indexAxis: "y" as const,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { min: 0, ticks: { color: muted, precision: 0 }, grid: { color: grid } },
      y: { ticks: { color: muted, font: { size: 10 } }, grid: { display: false } },
    },
  };

  const tabs = [
    { id: "geral", label: "Geral" },
    ...(platforms ?? []).map((p) => ({ id: p.Code, label: p.Name.replace(" (Twitter)", "") })),
  ];
  const activePlatform = (platforms ?? []).find((p) => p.Code === tab);

  return (
    <div className="col-12 md:col-6 xl:col-3">
      <div className="aei-panel">
        <Head index="03" kicker="Monitoramento digital" title="Redes sociais"
          takeaway="Atenção pública ≠ intenção de voto." />

        <div className="flex flex-wrap" style={{ gap: "0.35rem", marginBottom: "0.9rem" }}>
          {tabs.map((t) => (
            <button key={t.id} type="button" className="aei-chip" style={{ minHeight: 32, padding: "0.26rem 0.7rem", fontSize: "0.72rem" }}
              aria-pressed={tab === t.id} onClick={() => setTab(t.id)}>
              {t.label}
            </button>
          ))}
        </div>

        {tab === "geral" ? (
          attention === null ? <Skeleton height="220px" borderRadius="12px" /> : topEntities.length === 0 ? (
            <div style={{ fontSize: "0.85rem", color: "var(--aei-muted)" }}>Sem dados carregados.</div>
          ) : (
            <>
              <div style={{ display: "flex", flexDirection: "column", gap: "0.4rem", marginBottom: "0.8rem" }}>
                {[
                  ["Publicações", fmt(totals.pubs)],
                  ["Interações", fmt(totals.eng)],
                  ["Entidades", String(totals.entities)],
                ].map(([l, v]) => (
                  <div key={l} className="flex align-items-center justify-content-between"
                    style={{ fontSize: "0.78rem", borderBottom: "1px solid var(--aei-border)", paddingBottom: "0.35rem" }}>
                    <span style={micro}>{l}</span>
                    <strong style={{ fontSize: "0.95rem", fontVariantNumeric: "tabular-nums" }}>{v}</strong>
                  </div>
                ))}
              </div>
              <div style={{ height: 176 }}>
                <Chart type="bar" data={data} options={options} style={{ height: "100%" }} />
              </div>
            </>
          )
        ) : (
          <div style={{
            border: "1px solid var(--aei-border)", borderRadius: 12, padding: "1rem 1.1rem",
            background: "var(--aei-surface-2)",
          }}>
            <div className="flex align-items-center justify-content-between" style={{ marginBottom: "0.55rem" }}>
              <span className="flex align-items-center gap-2" style={{ fontWeight: 650, fontSize: "0.9rem" }}>
                <i className={PLATFORM_ICON[activePlatform?.Code ?? ""] ?? "pi pi-at"}
                  style={{ color: "var(--aei-accent-text)" }} aria-hidden />
                {activePlatform?.Name ?? tab}
              </span>
              <Tag value={(PLATFORM_STATUS[activePlatform?.ApiStatus ?? ""] ?? { label: "Estado por confirmar", severity: "secondary" }).label}
                severity={(PLATFORM_STATUS[activePlatform?.ApiStatus ?? ""] ?? { severity: "secondary" }).severity} />
            </div>
            <p style={{ fontSize: "0.8rem", color: "var(--aei-muted)", lineHeight: 1.6, margin: 0 }}>
              Sem métricas por plataforma — veja o agregado em “Geral”.
            </p>
            <button type="button" className="aei-btn" style={{ marginTop: "0.8rem" }}
              onClick={() => navigate("/2027/sinais")}>
              ver sinais →
            </button>
          </div>
        )}

        <div style={{ flex: 1 }} />
        <Source fonte="API AEI" />
      </div>
    </div>
  );
}

export type { ResultRow };
