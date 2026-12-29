/**
 * Navegação do admin — as 21 rotas da spec §3.3, agrupadas. A rota é a
 * identidade (label derivado de `labelForRoute`), mesmo padrão da referência.
 */

export type NavItem = { label: string; icon: string; route: string };
export type NavGroup = { label: string; icon: string; items: NavItem[] };

export const navigation: NavGroup[] = [
  {
    label: "Dados",
    icon: "pi pi-database",
    items: [
      { label: "Visão Geral", icon: "pi pi-th-large", route: "/" },
      { label: "Eleições", icon: "pi pi-calendar", route: "/eleicoes" },
      { label: "Resultados", icon: "pi pi-chart-bar", route: "/resultados" },
      { label: "Partidos", icon: "pi pi-flag", route: "/partidos" },
      { label: "Candidatos", icon: "pi pi-users", route: "/candidatos" },
      { label: "Documentos", icon: "pi pi-file", route: "/documentos" },
      { label: "Fontes", icon: "pi pi-book", route: "/fontes" },
      { label: "Geografia", icon: "pi pi-map-marker", route: "/geografia" },
    ],
  },
  {
    label: "Ingestão",
    icon: "pi pi-download",
    items: [
      { label: "Conectores", icon: "pi pi-link", route: "/conectores" },
      { label: "Coleta", icon: "pi pi-cloud-download", route: "/coleta" },
      { label: "Processamento", icon: "pi pi-sync", route: "/processamento" },
    ],
  },
  {
    label: "Inteligência",
    icon: "pi pi-sparkles",
    items: [
      { label: "Previsões", icon: "pi pi-chart-line", route: "/previsoes" },
      { label: "Modelos", icon: "pi pi-clone", route: "/modelos" },
      { label: "IA", icon: "pi pi-brain", route: "/ia" },
      { label: "RAG", icon: "pi pi-search-plus", route: "/rag" },
    ],
  },
];

export const secondaryNavigation: NavGroup[] = [
  {
    label: "Operação",
    icon: "pi pi-eye",
    items: [
      { label: "Monitoramento", icon: "pi pi-heart", route: "/monitoramento" },
    ],
  },
  {
    label: "Acesso",
    icon: "pi pi-users",
    items: [
      { label: "Utilizadores", icon: "pi pi-user", route: "/utilizadores" },
      { label: "Permissões", icon: "pi pi-shield", route: "/permissoes" },
    ],
  },
  {
    label: "Sistema",
    icon: "pi pi-cog",
    items: [
      { label: "Auditoria", icon: "pi pi-history", route: "/auditoria" },
      { label: "Sistema", icon: "pi pi-cog", route: "/sistema" },
    ],
  },
];

/** Achata todos os itens para rótulo/rota. */
function flattenItems(): NavItem[] {
  const result: NavItem[] = [];
  for (const group of [...navigation, ...secondaryNavigation]) {
    for (const item of group.items) result.push(item);
  }
  return result;
}

const routeLabelMap: Record<string, string> = Object.fromEntries(
  flattenItems().map((item) => [item.route, item.label]),
);
routeLabelMap["/"] = "Visão Geral";

/** Rótulo de trilha para qualquer rota (inclusive as fora do menu). */
export function labelForRoute(pathname: string): string {
  return routeLabelMap[pathname] ?? "Visão Geral";
}

/** Itens achados (para o botão de pesquisa do topbar). */
export function searchNav(term: string): NavItem[] {
  const needle = term.trim().toLowerCase();
  if (!needle) return [];
  return flattenItems().filter((item) =>
    item.label.toLowerCase().includes(needle),
  );
}
