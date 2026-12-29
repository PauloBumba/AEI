import { ListPageShell } from "../components/ui/ListPageShell";
import { DataTablePanel } from "../components/ui/DataTablePanel";
import { Column } from "primereact/column";
import { StatusChip } from "../components/ui/StatusChip";
import { EmptyState, useApi } from "./common";

type Platform = {
  Id: number;
  Code: string;
  Name: string;
  ApiStatus: string;
};

const API_STATUS: Record<string, { label: string; bg: string; color: string }> =
  {
    ok: { label: "ligada", bg: "var(--uni-chip-green-bg)", color: "var(--uni-green)" },
    active: { label: "activa", bg: "var(--uni-chip-green-bg)", color: "var(--uni-green)" },
    requires_credentials: {
      label: "credenciais necessárias",
      bg: "var(--uni-chip-yellow-bg)",
      color: "var(--uni-yellow)",
    },
    restricted: {
      label: "restrita",
      bg: "var(--uni-chip-yellow-bg)",
      color: "var(--uni-yellow)",
    },
    disabled: {
      label: "desligada",
      bg: "var(--uni-hover)",
      color: "var(--uni-text-muted)",
    },
  };

/** §3.3 `/admin/conectores` — ligações de coleta por plataforma. */
export function ConectoresPage() {
  const { data, error, loading, retry } = useApi<Platform[]>(
    "/api/social-platforms",
  );
  const rows = data ?? [];

  return (
    <ListPageShell
      title="Conectores"
      singular="conector"
      plural="conectores"
      total={rows.length}
      loading={loading}
      error={error}
      onRetry={retry}
    >
      {rows.length === 0 && !loading && !error && (
        <EmptyState
          icon="pi pi-link"
          title="Sem dados carregados"
          text="Nenhuma plataforma configurada."
        />
      )}
      {rows.length > 0 && (
        <DataTablePanel value={rows} loading={loading} size="small">
          <Column field="Name" header="Plataforma" sortable />
          <Column field="Code" header="Código" style={{ width: 120 }} />
          <Column
            header="Estado da API"
            style={{ width: 220 }}
            body={(row: Platform) => {
              const status = API_STATUS[row.ApiStatus] ?? {
                label: row.ApiStatus,
                bg: "var(--uni-hover)",
                color: "var(--uni-text-secondary)",
              };
              return (
                <StatusChip
                  label={status.label}
                  background={status.bg}
                  color={status.color}
                  title={row.ApiStatus}
                />
              );
            }}
          />
        </DataTablePanel>
      )}
    </ListPageShell>
  );
}
