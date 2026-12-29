import { useMemo } from "react";
import { ListPageShell } from "../components/ui/ListPageShell";
import { DataTablePanel } from "../components/ui/DataTablePanel";
import { Column } from "primereact/column";
import { StatusChip } from "../components/ui/StatusChip";
import { EmptyState, useApi } from "./common";

type Indicator = {
  id: string;
  name: string;
  status: string;
  statusLabel: string;
  source: string;
  period: string | null;
};
type Catalog = { updatedAt: string; items: Indicator[] };

type SourceRow = {
  source: string;
  indicators: number;
  available: number;
  periods: string;
};

/**
 * §3.3 `/admin/fontes` — fontes declaradas nos próprios indicadores do
 * catálogo (nada inventado: a lista vem da API).
 */
export function FontesPage() {
  const { data, error, loading, retry } = useApi<Catalog>(
    "/api/catalog/indicators",
  );

  const rows = useMemo<SourceRow[]>(() => {
    const map = new Map<string, SourceRow>();
    for (const item of data?.items ?? []) {
      const key = item.source || "sem fonte declarada";
      const current = map.get(key) ?? {
        source: key,
        indicators: 0,
        available: 0,
        periods: "",
      };
      current.indicators += 1;
      if (item.status === "ok") current.available += 1;
      if (item.period && !current.periods.includes(item.period)) {
        current.periods = current.periods
          ? `${current.periods}, ${item.period}`
          : item.period;
      }
      map.set(key, current);
    }
    return [...map.values()].sort((a, b) => b.indicators - a.indicators);
  }, [data]);

  return (
    <ListPageShell
      title="Fontes"
      singular="fonte"
      plural="fontes"
      total={rows.length}
      loading={loading}
      note={data ? `catálogo ${data.updatedAt}` : undefined}
      error={error}
      onRetry={retry}
    >
      {rows.length === 0 && !loading && !error && (
        <EmptyState
          icon="pi pi-book"
          title="Sem dados carregados"
          text="O catálogo de indicadores ainda não declara fontes."
        />
      )}
      {rows.length > 0 && (
        <DataTablePanel value={rows} loading={loading} size="small">
          <Column field="source" header="Fonte" sortable />
          <Column
            header="Indicadores"
            body={(row: SourceRow) => `${row.available}/${row.indicators}`}
            style={{ width: 130 }}
          />
          <Column
            header="Períodos"
            body={(row: SourceRow) => row.periods || "—"}
            style={{ width: 240 }}
          />
          <Column
            header="Estado"
            style={{ width: 140 }}
            body={(row: SourceRow) => (
              <StatusChip
                label={
                  row.available === row.indicators
                    ? "completa"
                    : row.available > 0
                      ? "parcial"
                      : "pendente"
                }
                background={
                  row.available === row.indicators
                    ? "var(--uni-chip-green-bg)"
                    : row.available > 0
                      ? "var(--uni-chip-yellow-bg)"
                      : "var(--uni-hover)"
                }
                color={
                  row.available === row.indicators
                    ? "var(--uni-green)"
                    : row.available > 0
                      ? "var(--uni-yellow)"
                      : "var(--uni-text-muted)"
                }
              />
            )}
          />
        </DataTablePanel>
      )}
    </ListPageShell>
  );
}
