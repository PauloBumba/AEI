import { ListPageShell } from "../components/ui/ListPageShell";
import { EmptyState } from "./common";

/**
 * §3.3 `/admin/auditoria` — "as ações administrativas são auditadas"
 * (restrição 14 da spec). Estado honesto: o registo de auditoria ainda não
 * tem endpoint publicado.
 */
export function AuditoriaPage() {
  return (
    <ListPageShell
      title="Auditoria"
      singular="registo"
      plural="registos"
      total={0}
      loading={false}
    >
      <EmptyState
        icon="pi pi-history"
        title="Sem dados carregados"
        text="Os registos de auditoria das ações administrativas aparecem aqui quando o backend publicar o endpoint de consulta (§6.4)."
      />
    </ListPageShell>
  );
}
