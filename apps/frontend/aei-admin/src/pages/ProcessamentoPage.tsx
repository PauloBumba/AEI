import { ListPageShell } from "../components/ui/ListPageShell";
import { StatusChip } from "../components/ui/StatusChip";
import { Panel, fmtDateTime, fmtInt, useApi } from "./common";

type Pipeline = {
  publications: number;
  analyses: number;
  entityLinks: number;
  recentRuns: {
    id?: number;
    kind?: string;
    startedAt?: string;
    finishedAt?: string;
    status?: string;
  }[];
};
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

/** §3.3 `/admin/processamento` — pipeline de ingestão/análise e frescor. */
export function ProcessamentoPage() {
  const pipeline = useApi<Pipeline>("/api/pipeline/status");
  const freshness = useApi<Freshness>("/api/data/freshness");

  return (
    <ListPageShell
      title="Processamento"
      singular="conjunto"
      plural="conjuntos"
      total={freshness.data?.datasets.length ?? 0}
      loading={pipeline.loading || freshness.loading}
      error={pipeline.error ?? freshness.error}
      onRetry={() => {
        pipeline.retry();
        freshness.retry();
      }}
    >
      <div className="uni-dash-grid-3" style={{ display: "grid", gap: 16 }}>
        {[
          ["Publicações processadas", pipeline.data?.publications],
          ["Análises IA", pipeline.data?.analyses],
          ["Ligações de entidades", pipeline.data?.entityLinks],
        ].map(([label, value]) => (
          <div key={String(label)} className="uni-dash-stat">
            <div className="uni-dash-stat-text">
              <span className="uni-dash-stat-label">{String(label)}</span>
              <span className="uni-dash-stat-value">
                {pipeline.loading ? "…" : value != null ? fmtInt(Number(value)) : "—"}
              </span>
            </div>
          </div>
        ))}
      </div>

      <Panel title="Datasets">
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
                  {dataset.lastUpdate
                    ? `actualizado ${fmtDateTime(dataset.lastUpdate)}`
                    : "sem data de actualização"}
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

      <Panel title="Corridas recentes">
        {pipeline.data && pipeline.data.recentRuns.length === 0 && (
          <div className="uni-dash-empty">
            Sem corridas registadas (recentRuns vazio na API)
          </div>
        )}
        {pipeline.data?.recentRuns.map((run, index) => (
          <div key={run.id ?? index} className="uni-dash-row">
            <div className="uni-dash-row-body">
              <div className="uni-dash-row-title">
                {run.kind ?? `corrida ${run.id ?? index + 1}`}
              </div>
              <div className="uni-dash-row-sub">
                {run.startedAt ? fmtDateTime(run.startedAt) : "—"}
                {run.finishedAt ? ` → ${fmtDateTime(run.finishedAt)}` : ""}
              </div>
            </div>
            <StatusChip
              label={run.status ?? "—"}
              background="var(--uni-hover)"
              color="var(--uni-text-secondary)"
            />
          </div>
        ))}
      </Panel>
    </ListPageShell>
  );
}
