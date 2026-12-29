import { ListPageShell } from "../components/ui/ListPageShell";
import { DataTablePanel } from "../components/ui/DataTablePanel";
import { Column } from "primereact/column";
import { StatusChip } from "../components/ui/StatusChip";
import { useApi } from "./common";

type Election = {
  Id: number;
  Year: number;
  Type: string;
  FirstRoundDate: string | null;
  SecondRoundDate: string | null;
  OfficialSource: string | null;
};

const TYPE_LABEL: Record<string, string> = {
  presidencial: "Presidenciais",
  legislativas: "Legislativas",
  gerais: "Gerais",
  municipais: "Municipais",
  autarquicas: "Autárquicas",
};

/** §3.3 `/admin/eleicoes` — ciclos eleitorais carregados na BD. */
export function EleicoesPage() {
  const { data, error, loading, retry } = useApi<Election[]>("/api/elections");
  const rows = data ?? [];

  return (
    <ListPageShell
      title="Eleições"
      singular="ciclo"
      plural="ciclos"
      total={rows.length}
      loading={loading}
      error={error}
      onRetry={retry}
    >
      <DataTablePanel
        value={rows}
        loading={loading}
        emptyMessage="Sem ciclos carregados"
        size="small"
      >
        <Column
          field="Year"
          header="Ano"
          style={{ width: 90 }}
          sortable
        />
        <Column
          field="Type"
          header="Tipo"
          body={(row: Election) => TYPE_LABEL[row.Type] ?? row.Type}
        />
        <Column
          header="1.ª volta"
          body={(row: Election) =>
            row.FirstRoundDate
              ? new Date(row.FirstRoundDate).toLocaleDateString("pt-PT")
              : "—"
          }
          style={{ width: 120 }}
        />
        <Column
          header="2.ª volta"
          body={(row: Election) =>
            row.SecondRoundDate
              ? new Date(row.SecondRoundDate).toLocaleDateString("pt-PT")
              : "—"
          }
          style={{ width: 120 }}
        />
        <Column
          header="Resultados"
          body={(row: Election) =>
            row.Year === 2022 ? (
              <StatusChip
                label="carregados"
                background="var(--uni-chip-green-bg)"
                color="var(--uni-green)"
              />
            ) : (
              <StatusChip
                label="sem dados"
                background="var(--uni-hover)"
                color="var(--uni-text-muted)"
                title="Nenhum resultado oficial carregado para este ciclo"
              />
            )
          }
          style={{ width: 130 }}
        />
        <Column
          field="OfficialSource"
          header="Fonte oficial"
          body={(row: Election) => row.OfficialSource ?? "—"}
        />
      </DataTablePanel>
    </ListPageShell>
  );
}
