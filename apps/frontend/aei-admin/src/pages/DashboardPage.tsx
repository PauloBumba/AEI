import { useNavigate } from "react-router-dom";
import { ErrorBanner } from "../components/ui/ErrorBanner";
import { LoadingBlock } from "../components/ui/LoadingBlock";
import { StatusChip } from "../components/ui/StatusChip";
import { MetricChart } from "../components/ui/MetricChart";
import { Panel, ageLabel, fmtInt, fmtPct, useApi } from "./common";

type Status = { service: string; status: string; time: string };
type Pipeline = {
  publications: number;
  analyses: number;
  entityLinks: number;
  recentRuns: unknown[];
};
type Election = { Id: number; Year: number; Type: string };
type CatalogItem = {
  id: string;
  name: string;
  status: string;
  statusLabel: string;
  source: string;
  period: string | null;
};
type Catalog = { updatedAt: string; items: CatalogItem[] };
type Freshness = {
  generatedAt: string;
  datasets: {
    dataset: string;
    records: number;
    lastUpdate: string | null;
    ageHours: number | null;
    status: string;
  }[];
};
type Estimate = {
  candidateId: number;
  candidate: { ballotName: string; fullName: string } | null;
  pointEstimate: number;
  lowerBound: number;
  upperBound: number;
  uncertaintyNote: string | null;
};
type Signal = {
  Id: number;
  Scope: string;
  EntityType: string;
  EntityReference: string;
  PublicationsCount: number;
  TotalEngagement: number | null;
  WindowStart: string;
};
type Predictions = {
  run: {
    id: number;
    runAt: string;
    model: { name: string; version: string; methodology: string };
    inputSnapshot: string | null;
  };
  estimates: Estimate[];
};

const FRESHNESS_CHIP: Record<string, { bg: string; color: string }> = {
  fresh: { bg: "var(--uni-chip-green-bg)", color: "var(--uni-green)" },
  aging: { bg: "var(--uni-chip-yellow-bg)", color: "var(--uni-yellow)" },
  stale: { bg: "var(--uni-chip-red-bg)", color: "var(--uni-red)" },
};

function Stat({
  icon,
  iconClass,
  label,
  value,
  sub,
  onClick,
}: {
  icon: string;
  iconClass?: string;
  label: string;
  value: string;
  sub?: string;
  onClick?: () => void;
}) {
  return (
    <button
      type="button"
      className="uni-dash-stat"
      onClick={onClick}
      disabled={!onClick}
      style={{ textAlign: "left", cursor: onClick ? "pointer" : "default" }}
    >
      <div className={`uni-dash-stat-icon ${iconClass ?? ""}`}>
        <i className={icon} />
      </div>
      <div className="uni-dash-stat-text">
        <span className="uni-dash-stat-label">{label}</span>
        <span className="uni-dash-stat-value">{value}</span>
        {sub && <span className="uni-dash-stat-sub">{sub}</span>}
      </div>
    </button>
  );
}

function ViewAll({ to, label }: { to: string; label: string }) {
  const navigate = useNavigate();
  return (
    <button
      type="button"
      className="uni-dash-view-all"
      onClick={() => navigate(to)}
    >
      {label} <i className="pi pi-angle-right" />
    </button>
  );
}

/**
 * Painel administrativo (§3.3 `/admin`) — mesmas classes `uni-dash-*` da
 * referência, dados REAIS da API AEI (status, pipeline, eleições, catálogo,
 * frescor e previsões). Sem invenção: o que está vazio aparece vazio.
 */
export function DashboardPage() {
  const status = useApi<Status>("/api/status");
  const pipeline = useApi<Pipeline>("/api/pipeline/status");
  const elections = useApi<Election[]>("/api/elections");
  const catalog = useApi<Catalog>("/api/catalog/indicators");
  const freshness = useApi<Freshness>("/api/data/freshness");
  const predictions = useApi<Predictions>("/api/predictions/latest");
  const signals = useApi<Signal[]>("/api/signals/attention");
  const navigate = useNavigate();

  const loading =
    status.loading || pipeline.loading || elections.loading || catalog.loading;
  const error = status.error ?? pipeline.error ?? elections.error ?? catalog.error;

  const apiOnline = status.data?.status === "ok";
  const cycles = elections.data?.length ?? 0;
  const indicatorOk =
    catalog.data?.items.filter((item) => item.status === "ok").length ?? 0;

  const estimates = (predictions.data?.estimates ?? [])
    .filter((estimate) => estimate.candidate)
    .slice(0, 6);

  return (
    <div className="uni-dash-page">
      {error && <ErrorBanner message={error} onRetry={() => status.retry()} />}

      <div className="uni-dash-stats">
        <Stat
          icon="pi pi-heart"
          iconClass={apiOnline ? "is-green" : "is-critical"}
          label="API AEI"
          value={apiOnline ? "Online" : "Indisponível"}
          sub={status.data ? `actualizado ${ageLabel(status.data.time)}` : undefined}
          onClick={() => navigate("/monitoramento")}
        />
        <Stat
          icon="pi pi-database"
          label="Publicações"
          value={loading ? "…" : fmtInt(pipeline.data?.publications ?? 0)}
          sub="coletadas no pipeline"
          onClick={() => navigate("/processamento")}
        />
        <Stat
          icon="pi pi-sparkles"
          label="Análises IA"
          value={loading ? "…" : fmtInt(pipeline.data?.analyses ?? 0)}
          sub={`${fmtInt(pipeline.data?.entityLinks ?? 0)} ligações de entidades`}
          onClick={() => navigate("/processamento")}
        />
        <Stat
          icon="pi pi-calendar"
          label="Ciclos eleitorais"
          value={loading ? "…" : String(cycles)}
          sub={
            catalog.data
              ? `${indicatorOk}/${catalog.data.items.length} indicadores disponíveis`
              : undefined
          }
          onClick={() => navigate("/eleicoes")}
        />
      </div>

      <div className="uni-dash-layout">
        <div className="uni-dash-main">
          <Panel
            title="Previsões · ciclo 2027"
            action={<ViewAll to="/previsoes" label="Ver previsões" />}
          >
            {predictions.loading && <LoadingBlock />}
            {!predictions.loading && predictions.error && (
              <ErrorBanner
                message={predictions.error}
                onRetry={() => predictions.retry()}
              />
            )}
            {estimates.length > 0 && (
              <>
                <MetricChart
                  type="bar"
                  ariaLabel="Estimativas de voto por candidato (atenção, não é intenção de voto)"
                  label="Estimativa %"
                  labels={estimates.map(
                    (estimate) => estimate.candidate?.ballotName ?? "—",
                  )}
                  values={estimates.map((estimate) => estimate.pointEstimate)}
                  height={220}
                />
                <p
                  style={{
                    fontSize: 11,
                    color: "var(--uni-text-muted)",
                    marginTop: 8,
                  }}
                >
                  Atenção ≠ intenção de voto. Intervalos e notas de incerteza em
                  Previsões.
                </p>
              </>
            )}
            {!predictions.loading &&
              !predictions.error &&
              estimates.length === 0 && (
                <p style={{ fontSize: 12, color: "var(--uni-text-muted)" }}>
                  Sem estimativas carregadas.
                </p>
              )}
          </Panel>

          <Panel
            title="Sinais de atenção · 7 dias"
            action={<ViewAll to="/coleta" label="Ver coleta" />}
          >
            {signals.loading && <LoadingBlock />}
            {signals.error && (
              <p style={{ fontSize: 12, color: "var(--uni-red)" }}>
                {signals.error}
              </p>
            )}
            {signals.data && signals.data.length === 0 && (
              <div className="uni-dash-empty">
                Sem sinais de atenção na janela de 7 dias
              </div>
            )}
            {signals.data?.slice(0, 6).map((signal) => (
              <div key={signal.Id} className="uni-dash-row">
                <div className="uni-dash-row-body">
                  <div className="uni-dash-row-title">
                    {signal.EntityReference}
                  </div>
                  <div className="uni-dash-row-sub">
                    {signal.EntityType} · {signal.Scope} ·{" "}
                    {fmtInt(signal.PublicationsCount)} publicações
                  </div>
                </div>
                <StatusChip
                  label={`${fmtInt(signal.TotalEngagement ?? 0)} eng.`}
                  background="var(--uni-chip-blue-bg)"
                  color="var(--uni-accent)"
                />
              </div>
            ))}
            <p
              style={{
                fontSize: 11,
                color: "var(--uni-text-muted)",
                marginTop: 6,
              }}
            >
              Atenção ≠ intenção de voto.
            </p>
          </Panel>

          <Panel
            title="Ciclos eleitorais"
            action={<ViewAll to="/eleicoes" label="Ver eleições" />}
          >
            {elections.loading && <LoadingBlock />}
            {elections.data?.map((election) => (
              <div key={election.Id} className="uni-dash-row">
                <div className="uni-dash-row-body">
                  <div className="uni-dash-row-title">
                    {election.Year} · {election.Type}
                  </div>
                  <div className="uni-dash-row-sub">
                    {election.Year === 2022
                      ? "Resultados oficiais carregados"
                      : "Sem resultados carregados"}
                  </div>
                </div>
                <StatusChip
                  label={election.Year === 2022 ? "com dados" : "sem dados"}
                  background={
                    election.Year === 2022
                      ? "var(--uni-chip-green-bg)"
                      : "var(--uni-hover)"
                  }
                  color={
                    election.Year === 2022
                      ? "var(--uni-green)"
                      : "var(--uni-text-muted)"
                  }
                />
              </div>
            ))}
            {elections.data && elections.data.length === 0 && (
              <div className="uni-dash-empty">Sem ciclos carregados</div>
            )}
          </Panel>
        </div>

        <div className="uni-dash-side">
          <Panel
            title="Estado do pipeline"
            action={<ViewAll to="/processamento" label="Detalhe" />}
          >
            {pipeline.loading && <LoadingBlock />}
            {pipeline.data && (
              <div style={{ display: "flex", flexDirection: "column", gap: 8 }}>
                {[
                  ["Publicações", pipeline.data.publications],
                  ["Análises IA", pipeline.data.analyses],
                  ["Ligações de entidades", pipeline.data.entityLinks],
                ].map(([label, value]) => (
                  <div
                    key={String(label)}
                    className="flex align-items-center justify-content-between"
                    style={{ fontSize: 12 }}
                  >
                    <span style={{ color: "var(--uni-text-secondary)" }}>
                      {label}
                    </span>
                    <strong>{fmtInt(Number(value))}</strong>
                  </div>
                ))}
              </div>
            )}
          </Panel>

          <Panel
            title="Frescor dos dados"
            action={<ViewAll to="/monitoramento" label="Monitorar" />}
          >
            {freshness.loading && <LoadingBlock />}
            {freshness.data?.datasets.slice(0, 5).map((dataset) => {
              const chip = FRESHNESS_CHIP[dataset.status] ?? {
                bg: "var(--uni-hover)",
                color: "var(--uni-text-secondary)",
              };
              return (
                <div key={dataset.dataset} className="uni-dash-row">
                  <div className="uni-dash-row-body">
                    <div className="uni-dash-row-title">{dataset.dataset}</div>
                    <div className="uni-dash-row-sub">
                      {fmtInt(dataset.records)} registos ·{" "}
                      {dataset.ageHours != null
                        ? `actualizado há ${Math.round(dataset.ageHours)} h`
                        : "sem data"}
                    </div>
                  </div>
                  <StatusChip
                    label={dataset.status}
                    background={chip.bg}
                    color={chip.color}
                  />
                </div>
              );
            })}
            {freshness.error && (
              <p style={{ fontSize: 12, color: "var(--uni-text-muted)" }}>
                Frescor indisponível.
              </p>
            )}
          </Panel>

          <Panel
            title="Catálogo de indicadores"
            action={<ViewAll to="/fontes" label="Fontes" />}
          >
            {catalog.loading && <LoadingBlock />}
            {catalog.data && (
              <div style={{ display: "flex", flexDirection: "column", gap: 6 }}>
                {catalog.data.items.slice(0, 6).map((item) => (
                  <div
                    key={item.id}
                    className="flex align-items-center justify-content-between gap-2"
                    style={{ fontSize: 12 }}
                  >
                    <span
                      style={{
                        color: "var(--uni-text)",
                        overflow: "hidden",
                        textOverflow: "ellipsis",
                        whiteSpace: "nowrap",
                      }}
                    >
                      {item.name}
                    </span>
                    <StatusChip
                      label={item.statusLabel}
                      background={
                        item.status === "ok"
                          ? "var(--uni-chip-green-bg)"
                          : item.status === "partial"
                            ? "var(--uni-chip-yellow-bg)"
                            : "var(--uni-hover)"
                      }
                      color={
                        item.status === "ok"
                          ? "var(--uni-green)"
                          : item.status === "partial"
                            ? "var(--uni-yellow)"
                            : "var(--uni-text-muted)"
                      }
                    />
                  </div>
                ))}
                <p
                  style={{
                    fontSize: 11,
                    color: "var(--uni-text-muted)",
                    marginTop: 4,
                  }}
                >
                  Actualizado {catalog.data.updatedAt} ·{" "}
                  {fmtPct(
                    (indicatorOk / Math.max(1, catalog.data.items.length)) * 100,
                  )}{" "}
                  disponível
                </p>
              </div>
            )}
          </Panel>
        </div>
      </div>
    </div>
  );
}
