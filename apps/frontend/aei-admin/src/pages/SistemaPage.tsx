import { ListPageShell } from "../components/ui/ListPageShell";
import { StatusChip } from "../components/ui/StatusChip";
import { Panel, fmtDateTime, useApi } from "./common";

type Status = { service: string; status: string; time: string };
type Freshness = {
  generatedAt: string;
  datasets: { dataset: string; records: number }[];
};

/** §3.3 `/admin/sistema` — identidade do serviço e estado operacional. */
export function SistemaPage() {
  const status = useApi<Status>("/api/status");
  const freshness = useApi<Freshness>("/api/data/freshness");
  const online = status.data?.status === "ok";

  return (
    <ListPageShell
      title="Sistema"
      singular="serviço"
      plural="serviços"
      total={1}
      loading={status.loading}
      error={status.error}
      onRetry={() => {
        status.retry();
        freshness.retry();
      }}
    >
      <div className="uni-dash-grid-2" style={{ display: "grid", gap: 16 }}>
        <Panel title="Serviço de API">
          {status.data ? (
            <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
              <div className="flex align-items-center gap-2">
                <strong style={{ fontSize: 14 }}>{status.data.service}</strong>
                <StatusChip
                  label={status.data.status}
                  background={
                    online
                      ? "var(--uni-chip-green-bg)"
                      : "var(--uni-chip-red-bg)"
                  }
                  color={online ? "var(--uni-green)" : "var(--uni-red)"}
                />
              </div>
              <div style={{ fontSize: 12, color: "var(--uni-text-secondary)" }}>
                Resposta: {fmtDateTime(status.data.time)}
              </div>
            </div>
          ) : (
            <p style={{ fontSize: 12, color: "var(--uni-text-muted)" }}>
              {status.loading ? "Carregando…" : "Serviço indisponível."}
            </p>
          )}
        </Panel>

        <Panel title="Ambiente">
          <div style={{ display: "flex", flexDirection: "column", gap: 8, fontSize: 12 }}>
            <div className="flex align-items-center justify-content-between">
              <span style={{ color: "var(--uni-text-secondary)" }}>
                Portal público
              </span>
              <a href="http://localhost:5173/" target="_blank" rel="noreferrer">
                localhost:5173
              </a>
            </div>
            <div className="flex align-items-center justify-content-between">
              <span style={{ color: "var(--uni-text-secondary)" }}>
                Administração
              </span>
              <span>localhost:5174/admin</span>
            </div>
            <div className="flex align-items-center justify-content-between">
              <span style={{ color: "var(--uni-text-secondary)" }}>API</span>
              <span>localhost:5000</span>
            </div>
          </div>
        </Panel>

        <Panel title="Cobertura do catálogo">
          {freshness.data ? (
            <div style={{ display: "flex", flexDirection: "column", gap: 6 }}>
              {freshness.data.datasets.map((dataset) => (
                <div
                  key={dataset.dataset}
                  className="flex align-items-center justify-content-between"
                  style={{ fontSize: 12 }}
                >
                  <span style={{ color: "var(--uni-text-secondary)" }}>
                    {dataset.dataset}
                  </span>
                  <strong>{dataset.records}</strong>
                </div>
              ))}
            </div>
          ) : (
            <p style={{ fontSize: 12, color: "var(--uni-text-muted)" }}>
              {freshness.loading ? "Carregando…" : "Sem dados."}
            </p>
          )}
        </Panel>
      </div>
    </ListPageShell>
  );
}
