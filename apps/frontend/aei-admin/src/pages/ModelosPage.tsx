import { ListPageShell } from "../components/ui/ListPageShell";
import { StatusChip } from "../components/ui/StatusChip";
import { EmptyState, fmtDateTime, useApi } from "./common";

type Predictions = {
  run: {
    id: number;
    runAt: string;
    modelId: number;
    model: {
      id: number;
      name: string;
      version: string;
      methodology: string;
      isActive: boolean;
    };
    inputSnapshot: string | null;
  };
  estimates: { id: number }[];
};

/** §3.3 `/admin/modelos` — modelo activo, metodologia e snapshot de input. */
export function ModelosPage() {
  const { data, error, loading, retry } = useApi<Predictions>(
    "/api/predictions/latest",
  );

  const run = data?.run;

  return (
    <ListPageShell
      title="Modelos"
      singular="modelo"
      plural="modelos"
      total={run ? 1 : 0}
      loading={loading}
      error={error}
      onRetry={retry}
    >
      {!run && !loading && !error && (
        <EmptyState
          icon="pi pi-clone"
          title="Sem dados carregados"
          text="Nenhum modelo com corrida de previsão registada."
        />
      )}

      {run && (
        <div className="uni-dash-grid-2" style={{ display: "grid", gap: 16 }}>
          <div className="uni-panel">
            <div className="uni-panel-header">
              <h2>Modelo activo</h2>
              <StatusChip
                label={run.model.isActive ? "activo" : "inactivo"}
                background={
                  run.model.isActive
                    ? "var(--uni-chip-green-bg)"
                    : "var(--uni-hover)"
                }
                color={
                  run.model.isActive
                    ? "var(--uni-green)"
                    : "var(--uni-text-muted)"
                }
              />
            </div>
            <div className="uni-panel-body">
              <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
                <div>
                  <div style={{ fontSize: 12, color: "var(--uni-text-muted)" }}>
                    Nome
                  </div>
                  <strong style={{ fontSize: 14 }}>
                    {run.model.name} · v{run.model.version}
                  </strong>
                </div>
                <div>
                  <div style={{ fontSize: 12, color: "var(--uni-text-muted)" }}>
                    Última corrida
                  </div>
                  <span style={{ fontSize: 13 }}>
                    #{run.id} · {fmtDateTime(run.runAt)}
                  </span>
                </div>
                <div>
                  <div style={{ fontSize: 12, color: "var(--uni-text-muted)" }}>
                    Estimativas na corrida
                  </div>
                  <span style={{ fontSize: 13 }}>
                    {data?.estimates.length ?? 0}
                  </span>
                </div>
              </div>
            </div>
          </div>

          <div className="uni-panel">
            <div className="uni-panel-header">
              <h2>Metodologia</h2>
            </div>
            <div className="uni-panel-body">
              <p
                style={{
                  fontSize: 12,
                  color: "var(--uni-text-secondary)",
                  lineHeight: 1.6,
                }}
              >
                {run.model.methodology}
              </p>
            </div>
          </div>

          <div className="uni-panel" style={{ gridColumn: "1 / -1" }}>
            <div className="uni-panel-header">
              <h2>Snapshot de input</h2>
            </div>
            <div className="uni-panel-body">
              <pre
                style={{
                  fontSize: 11,
                  color: "var(--uni-text-secondary)",
                  whiteSpace: "pre-wrap",
                  wordBreak: "break-word",
                  margin: 0,
                }}
              >
                {run.inputSnapshot ?? "Sem snapshot registado."}
              </pre>
            </div>
          </div>
        </div>
      )}
    </ListPageShell>
  );
}
