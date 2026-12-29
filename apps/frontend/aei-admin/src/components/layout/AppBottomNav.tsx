interface AppBottomNavProps {
  activeRoute: string;
  onNavigate: (route: string) => void;
  mobileOpen: boolean;
  onToggleMenu: () => void;
}

/**
 * Barra de navegação inferior (padrão app mobile) — idêntica à referência:
 * só aparece abaixo de 992px via CSS; no desktop fica display:none.
 */
const ITEMS = [
  { label: "Início", icon: "pi pi-th-large", route: "/" },
  { label: "Eleições", icon: "pi pi-calendar", route: "/eleicoes" },
  { label: "Resultados", icon: "pi pi-chart-bar", route: "/resultados" },
] as const;

function isActive(activeRoute: string, route: string): boolean {
  return activeRoute === route || activeRoute.startsWith(`${route}/`);
}

/** Vibração curta — feedback tátil; no-op no desktop/iOS. */
function tap() {
  navigator.vibrate?.(12);
}

export function AppBottomNav({
  activeRoute,
  onNavigate,
  mobileOpen,
  onToggleMenu,
}: AppBottomNavProps) {
  const handleNavigate = (route: string) => {
    tap();
    onNavigate(route);
  };

  const handleOpenMenu = () => {
    tap();
    onToggleMenu();
  };

  // id estável: o clique-fora do AppLayout exclui .layout-bottomnav —
  // sem isso o toque que abre o drawer é lido como clique fora e fecha.
  return (
    <nav className="layout-bottomnav" id="app-bottomnav" aria-label="Navegação inferior">
      {ITEMS.map((item) => (
        <button
          key={item.route}
          className={`layout-bottomnav-item ${isActive(activeRoute, item.route) ? "active" : ""}`}
          aria-current={isActive(activeRoute, item.route) ? "page" : undefined}
          onClick={() => handleNavigate(item.route)}
        >
          <i className={item.icon} />
          <span>{item.label}</span>
        </button>
      ))}
      <button
        className={`layout-bottomnav-item ${mobileOpen ? "active" : ""}`}
        aria-expanded={mobileOpen}
        aria-label="Abrir menu completo"
        onClick={handleOpenMenu}
      >
        <i className="pi pi-bars" />
        <span>Menu</span>
      </button>
    </nav>
  );
}
