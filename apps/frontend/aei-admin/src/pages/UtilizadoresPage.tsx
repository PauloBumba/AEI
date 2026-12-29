import { ListPageShell } from "../components/ui/ListPageShell";
import { EmptyState } from "./common";

/**
 * §3.3 `/admin/utilizadores` — gestão de contas administrativas (§6.4).
 * Estado honesto: o backend ainda não expõe endpoints de utilizadores
 * (§2.2: acesso por convite administrativo, sem registo público).
 */
export function UtilizadoresPage() {
  return (
    <ListPageShell
      title="Utilizadores"
      singular="utilizador"
      plural="utilizadores"
      total={0}
      loading={false}
    >
      <EmptyState
        icon="pi pi-user"
        title="Sem dados carregados"
        text="A gestão de contas administrativas (convidar, gerir, suspender) fica disponível quando o módulo de identidade publicar os endpoints. Não existe registo público de administradores (§2.2)."
      />
    </ListPageShell>
  );
}
