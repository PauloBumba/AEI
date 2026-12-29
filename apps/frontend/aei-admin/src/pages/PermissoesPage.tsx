import { ListPageShell } from "../components/ui/ListPageShell";
import { EmptyState } from "./common";

/**
 * §3.3 `/admin/permissoes` — permissões configuráveis (§2.2/§6.4).
 * Estado honesto: a matriz de permissões será configurável no backend;
 * ocultar funcionalidades no frontend não substitui autorização no servidor.
 */
export function PermissoesPage() {
  return (
    <ListPageShell
      title="Permissões"
      singular="permissão"
      plural="permissões"
      total={0}
      loading={false}
    >
      <EmptyState
        icon="pi pi-shield"
        title="Sem dados carregados"
        text="A configuração de permissões será definida no backend: toda ação administrativa deverá ser autorizada no servidor (§2.2). Ocultar funcionalidades no frontend não basta."
      />
    </ListPageShell>
  );
}
