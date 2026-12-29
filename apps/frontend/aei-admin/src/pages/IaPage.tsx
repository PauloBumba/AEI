import { ListPageShell } from "../components/ui/ListPageShell";
import { DataTablePanel } from "../components/ui/DataTablePanel";
import { Column } from "primereact/column";
import { StatusChip } from "../components/ui/StatusChip";
import { EmptyState, fmtInt, useApi } from "./common";

type Provider = {
  Id: number;
  Name: string;
  Kind: string;
  Endpoint: string | null;
  Model: string | null;
  Priority: number;
  Enabled: boolean;
  MonthlyTokenBudget: number | null;
  TokensUsedThisMonth: number;
  LastError: string | null;
  LastUsedAt: string | null;
};

/** §3.3 `/admin/ia` — providers de IA registados (§6.4/gestão técnica). */
export function IaPage() {
  const { data, error, loading, retry } = useApi<Provider[]>(
    "/api/ai/providers",
  );
  const rows = data ?? [];

  return (
    <ListPageShell
      title="IA"
      singular="provider"
      plural="providers"
      total={rows.length}
      loading={loading}
      error={error}
      onRetry={retry}
    >
      {rows.length === 0 && !loading && !error && (
        <EmptyState
          icon="pi pi-brain"
          title="Sem dados carregados"
          text="Nenhum provider de IA registado."
        />
      )}
      {rows.length > 0 && (
        <DataTablePanel value={rows} loading={loading} size="small">
          <Column field="Name" header="Nome" sortable />
          <Column field="Kind" header="Tipo" style={{ width: 110 }} />
          <Column
            field="Model"
            header="Modelo"
            style={{ width: 150 }}
            body={(row: Provider) => row.Model ?? "—"}
          />
          <Column
            header="Estado"
            style={{ width: 110 }}
            body={(row: Provider) => (
              <StatusChip
                label={row.Enabled ? "activo" : "inactivo"}
                background={
                  row.Enabled
                    ? "var(--uni-chip-green-bg)"
                    : "var(--uni-hover)"
                }
                color={
                  row.Enabled ? "var(--uni-green)" : "var(--uni-text-muted)"
                }
              />
            )}
          />
          <Column
            header="Tokens/mês"
            style={{ width: 140 }}
            body={(row: Provider) =>
              `${fmtInt(row.TokensUsedThisMonth)}${
                row.MonthlyTokenBudget != null
                  ? ` / ${fmtInt(row.MonthlyTokenBudget)}`
                  : ""
              }`
            }
          />
          <Column
            header="Último erro"
            body={(row: Provider) =>
              row.LastError ? (
                <span style={{ color: "var(--uni-red)", fontSize: 12 }}>
                  {row.LastError}
                </span>
              ) : (
                "—"
              )
            }
          />
        </DataTablePanel>
      )}
    </ListPageShell>
  );
}
