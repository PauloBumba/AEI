import { ListPageShell } from "../components/ui/ListPageShell";
import { DataTablePanel } from "../components/ui/DataTablePanel";
import { Column } from "primereact/column";
import { StatusChip } from "../components/ui/StatusChip";
import { EmptyState, ageLabel, useApi } from "./common";

type DocumentItem = {
  id: number;
  title: string;
  documentType: string | null;
  source: string | null;
  createdAt: string | null;
};
type Catalog = { updatedAt: string; items: DocumentItem[] };

/** §3.3 `/admin/documentos` — catálogo de documentos (§6.1 honesto). */
export function DocumentosPage() {
  const { data, error, loading, retry } = useApi<Catalog>(
    "/api/catalog/documents",
  );
  const items = data?.items ?? [];

  return (
    <ListPageShell
      title="Documentos"
      singular="documento"
      plural="documentos"
      total={items.length}
      loading={loading}
      note={data ? `catálogo actualizado ${data.updatedAt}` : undefined}
      error={error}
      onRetry={retry}
    >
      {items.length === 0 && !loading && !error && (
        <EmptyState
          icon="pi pi-file"
          title="Sem dados carregados"
          text="Nenhum documento no catálogo. A ingestão de documentos oficiais (leis, programas, discursos) entra pelo pipeline de coleta."
        />
      )}
      {items.length > 0 && (
        <DataTablePanel value={items} loading={loading} size="small">
          <Column field="title" header="Título" />
          <Column
            field="documentType"
            header="Tipo"
            style={{ width: 140 }}
            body={(row: DocumentItem) => row.documentType ?? "—"}
          />
          <Column
            field="source"
            header="Fonte"
            style={{ width: 160 }}
            body={(row: DocumentItem) => row.source ?? "—"}
          />
          <Column
            header="Criado"
            style={{ width: 130 }}
            body={(row: DocumentItem) => ageLabel(row.createdAt)}
          />
          <Column
            header="Estado"
            style={{ width: 120 }}
            body={() => (
              <StatusChip
                label="catalogado"
                background="var(--uni-chip-green-bg)"
                color="var(--uni-green)"
              />
            )}
          />
        </DataTablePanel>
      )}
    </ListPageShell>
  );
}
