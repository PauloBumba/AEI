import { ListPageShell } from "../components/ui/ListPageShell";
import { StatusChip } from "../components/ui/StatusChip";
import { Panel, ageLabel, fmtDateTime, fmtInt, useApi } from "./common";

type Status = { service: string; status: string; time: string };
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
type Pipeline = { publications: number; analyses: number; entityLinks: number };

/** §3.3 `/admin/monitoramento` — saúde da API e frescor operacional. */
export function MonitoramentoPage() {
  const status = useApi<Status>("/api/status");
  const freshness = useApi<Freshness>("/api/data/freshness");
  const pipeline = useApi<Pipeline>("/api/pipeline/status");

  const online = status.data?.status === "ok";

  return (
    <ListPageShell
      title="Monitoramento"
      singular="conjunto"
      plural="conjuntos"
      total={freshness.data?.datasets.length ?? 0}
      loading={status.loading || freshness.loading}
      error={status.error ?? freshness.error}
      onRetry={() => {
        status.retry();
        freshness.retry();
        pipeline.retry();
      }}
    >
      <div className="uni-dash-stats">
        <div className="uni-dash-stat">
          <div className={`uni-dash-stat-icon ${online ? "is-green" : "is-critical"}`}>
            <i className="pi pi-heart" />
          </div>
          <div className="uni-dash-stat-text">
            <span className="uni-dash-stat-label">API</span>
            <span className="uni-dash-stat-value">
              {status.loading ? "…" : online ? "Online" : "Falha"}
            </span>
            <span className="uni-dash-stat-sub">
              {status.data ? ageLabel(status.data.time) : "—"}
            </span>
          </div>
        </div>
        <div className="uni-dash-stat">
          <div className="uni-dash-stat-icon">
            <i className="pi pi-database" />
          </div>
          <div className="uni-dash-stat-text">
            <span className="uni-dash-stat-label">Publicações</span>
            <span className="uni-dash-stat-value">
              {pipeline.loading ? "…" : fmtInt(pipeline.data?.publications ?? 0)}
            </span>
            <span className="uni-dash-stat-sub">dataset principal</span>
          </div>
        </div>
        <div className="uni-dash-stat">
          <div className="uni-dash-stat-icon is-purple">
            <i className="pi pi-sparkles" />
          </div>
          <div className="uni-dash-stat-text">
            <span className="uni-dash-stat-label">Análises IA</span>
            <span className="uni-dash-stat-value">
              {pipeline.loading ? "…" : fmtInt(pipeline.data?.analyses ?? 0)}
            </span>
            <span className="uni-dash-stat-sub">
              {fmtInt(pipeline.data?.entityLinks ?? 0)} ligações
            </span>
          </div>
        </div>
      </div>

      <Panel
        title="Frescor dos datasets"
        action={
          freshness.data ? (
            <span style={{ fontSize: 11, color: "var(--uni-text-muted)" }}>
              {fmtDateTime(freshness.data.generatedAt)}
            </span>
          ) : undefined
        }
      >
        <div style={{ display: "flex", flexDirection: "column", gap: 8 }}>
          {freshness.loading && (
            <p style={{ fontSize: 12, color: "var(--uni-text-muted)" }}>
              Carregando…
            </p>
          )}
          {freshness.data?.datasets.map((dataset) => (
            <div key={dataset.dataset} className="uni-dash-row">
              <div className="uni-dash-row-body">
                <div className="uni-dash-row-title">{dataset.dataset}</div>
                <div className="uni-dash-row-sub">
                  {fmtInt(dataset.records)} registos ·{" "}
                  {dataset.ageHours != null
                    ? `há ${Math.round(dataset.ageHours)} h`
                    : "sem data"}
                </div>
              </div>
              <StatusChip
                label={dataset.status}
                background={
                  dataset.status === "fresh"
                    ? "var(--uni-chip-green-bg)"
                    : dataset.status === "aging"
                      ? "var(--uni-chip-yellow-bg)"
                      : "var(--uni-chip-red-bg)"
                }
                color={
                  dataset.status === "fresh"
                    ? "var(--uni-green)"
                    : dataset.status === "aging"
                      ? "var(--uni-yellow)"
                      : "var(--uni-red)"
                }
              />
            </div>
          ))}
          {freshness.data && freshness.data.datasets.length === 0 && (
            <div className="uni-dash-empty">Sem datasets registados</div>
          )}
        </div>
      </Panel>

      <Panel title="Serviço">
        {status.data && (
          <div style={{ fontSize: 12, color: "var(--uni-text-secondary)" }}>
            {status.data.service} · {status.data.status} ·{" "}
            {fmtDateTime(status.data.time)}
          </div>
        )}
        {status.error && (
          <div style={{ fontSize: 12, color: "var(--uni-red)" }}>
            {status.error}
          </div>
        )}
      </Panel>
    </ListPageShell>
  );
}
