import { ListPageShell } from "../components/ui/ListPageShell";
import { EmptyState } from "./common";

/**
 * §3.3 `/admin/rag` — módulo de pesquisa/geração sobre documentos.
 * Estado honesto: o RAG não está exposto na API pública (decisão "Opção A"
 * do observatório: responder com dados AEI ou dizer que não há) e o backend
 * de embeddings ainda não publica endpoints de gestão.
 */
export function RagPage() {
  return (
    <ListPageShell
      title="RAG"
      singular="índice"
      plural="índices"
      total={0}
      loading={false}
    >
      <EmptyState
        icon="pi pi-search-plus"
        title="Sem dados carregados"
        text="A consola RAG (índices de embeddings, documentos indexados e consultas) ainda não tem endpoints publicados. O pipeline de embeddings está em desenvolvimento no backend."
      />
    </ListPageShell>
  );
}
