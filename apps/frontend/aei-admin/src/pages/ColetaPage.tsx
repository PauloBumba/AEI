import { ListPageShell } from "../components/ui/ListPageShell";
import { DataTablePanel } from "../components/ui/DataTablePanel";
import { Column } from "primereact/column";
import { StatusChip } from "../components/ui/StatusChip";
import { Panel, fmtInt, useApi } from "./common";

type Platform = { Id: number; Code: string; Name: string; ApiStatus: string };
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

/**
 * §3.3 `/admin/coleta` — estado da ingestão: plataformas, frescor do dataset
 * de publicações e totais do pipeline.
 */
export function ColetaPage() {
  const platforms = useApi<Platform[]>("/api/social-platforms");
  const freshness = useApi<Freshness>("/api/data/freshness");
  const pipeline = useApi<Pipeline>("/api/pipeline/status");

  const pubs = freshness.data?.datasets.find((dataset) =>
    dataset.dataset.includes("publicações"),
  );
  const loading = platforms.loading || freshness.loading || pipeline.loading;
  const error = platforms.error ?? freshness.error ?? pipeline.error;

  return (
    <ListPageShell
      title="Coleta"
      singular="plataforma"
      plural="plataformas"
      total={platforms.data?.length ?? 0}
      loading={loading}
      error={error}
      onRetry={() => {
        platforms.retry();
        freshness.retry();
        pipeline.retry();
      }}
    >
      <div className="uni-dash-grid-2" style={{ display: "grid", gap: 16 }}>
        <Panel title="Dataset de publicações">
          {pubs ? (
            <div style={{ display: "flex", flexDirection: "column", gap: 8 }}>
              <div className="flex align-items-center justify-content-between">
                <span style={{ fontSize: 12, color: "var(--uni-text-secondary)" }}>
                  Registos coletados
                </span>
                <strong style={{ fontSize: 18 }}>
                  {fmtInt(pubs.records)}
                </strong>
              </div>
              <div className="flex align-items-center justify-content-between">
                <span style={{ fontSize: 12, color: "var(--uni-text-secondary)" }}>
                  Última actualização
                </span>
                <span style={{ fontSize: 12 }}>
                  {pubs.ageHours != null
                    ? `há ${Math.round(pubs.ageHours)} h`
                    : "—"}
                </span>
              </div>
              <div>
                <StatusChip
                  label={pubs.status}
                  background={
                    pubs.status === "fresh"
                      ? "var(--uni-chip-green-bg)"
                      : "var(--uni-chip-yellow-bg)"
                  }
                  color={
                    pubs.status === "fresh"
                      ? "var(--uni-green)"
                      : "var(--uni-yellow)"
                  }
                />
              </div>
            </div>
          ) : (
            <p style={{ fontSize: 12, color: "var(--uni-text-muted)" }}>
              {freshness.loading ? "Carregando…" : "Sem dados de frescor."}
            </p>
          )}
        </Panel>

        <Panel title="Totais do pipeline">
          {pipeline.data ? (
            <div style={{ display: "flex", flexDirection: "column", gap: 8 }}>
              {[
                ["Publicações", pipeline.data.publications],
                ["Análises IA", pipeline.data.analyses],
                ["Ligações", pipeline.data.entityLinks],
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
          ) : (
            <p style={{ fontSize: 12, color: "var(--uni-text-muted)" }}>
              {pipeline.loading ? "Carregando…" : "Sem dados do pipeline."}
            </p>
          )}
        </Panel>
      </div>

      <Panel title="Plataformas de coleta">
        <DataTablePanel
          panel={false}
          value={platforms.data ?? []}
          loading={platforms.loading}
          emptyMessage="Sem plataformas"
          size="small"
        >
          <Column field="Name" header="Plataforma" sortable />
          <Column field="Code" header="Código" style={{ width: 120 }} />
          <Column
            header="API"
            style={{ width: 200 }}
            body={(row: Platform) => (
              <StatusChip
                label={row.ApiStatus}
                background="var(--uni-hover)"
                color="var(--uni-text-secondary)"
              />
            )}
          />
        </DataTablePanel>
      </Panel>
    </ListPageShell>
  );
}
