import { ListPageShell } from "../components/ui/ListPageShell";
import { DataTablePanel } from "../components/ui/DataTablePanel";
import { Column } from "primereact/column";
import { EmptyState, fmtInt, useApi } from "./common";

type Province = {
  Id: number;
  Code: string;
  Name: string;
  Capital: string | null;
  Population: number | null;
};

/** §3.3 `/admin/geografia` — 21 províncias (cobertura do domínio). */
export function GeografiaPage() {
  const { data, error, loading, retry } = useApi<Province[]>("/api/provinces");
  const rows = data ?? [];

  return (
    <ListPageShell
      title="Geografia"
      singular="província"
      plural="províncias"
      total={rows.length}
      loading={loading}
      note={rows.length > 0 && rows.length < 21 ? "cobertura parcial" : "cobertura 21/21"}
      error={error}
      onRetry={retry}
    >
      {rows.length === 0 && !loading && !error && (
        <EmptyState
          icon="pi pi-map-marker"
          title="Sem dados carregados"
          text="Nenhuma província carregada na BD."
        />
      )}
      {rows.length > 0 && (
        <DataTablePanel value={rows} loading={loading} size="small">
          <Column field="Code" header="Código" style={{ width: 90 }} sortable />
          <Column field="Name" header="Província" sortable />
          <Column
            field="Capital"
            header="Capital"
            body={(row: Province) => row.Capital ?? "—"}
            style={{ width: 180 }}
          />
          <Column
            header="População"
            body={(row: Province) =>
              row.Population != null ? fmtInt(row.Population) : "—"
            }
            style={{ width: 140 }}
            sortable
          />
        </DataTablePanel>
      )}
    </ListPageShell>
  );
}
