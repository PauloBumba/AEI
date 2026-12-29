import { useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { Menu } from "primereact/menu";
import type { MenuItem } from "primereact/menuitem";
import {
  navigation,
  secondaryNavigation,
  type NavGroup,
  type NavItem,
} from "../../nav";
import { useAuth } from "../../auth";
import { Logo } from "../ui/Logo";
import { readStoredTheme, toggleTheme, type Theme } from "../../theme";

interface AppSidebarProps {
  activeRoute: string;
  onNavigate: (route: string) => void;
  collapsed: boolean;
  onToggleCollapse: () => void;
  onCloseMobile: () => void;
}

const ROLE_LABEL: Record<string, string> = {
  admin: "Administrador geral",
  operator: "Operador de dados",
  reviewer: "Revisor de conteúdo",
  technician: "Operador técnico",
};

export function AppSidebar({
  activeRoute,
  onNavigate,
  collapsed,
  onToggleCollapse,
  onCloseMobile,
}: AppSidebarProps) {
  const routerNavigate = useNavigate();
  const { user, logout } = useAuth();

  const displayName = user?.fullName?.trim() || user?.email || "—";
  const roleLabel = user ? (ROLE_LABEL[user.role] ?? user.role) : "—";
  const initials =
    displayName
      .split(" ")
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase() ?? "")
      .join("") || "AE";

  const [theme, setTheme] = useState<Theme>(readStoredTheme);
  const [userMenuOpen, setUserMenuOpen] = useState(false);
  const userMenuRef = useRef<Menu>(null);

  // null = sem escolha do utilizador → segue o grupo da rota ativa
  // (auto-open derivado, sem useEffect); "none" = tudo fechado.
  const [openGroup, setOpenGroup] = useState<string | "none" | null>(null);

  const handleToggleTheme = () => setTheme((current) => toggleTheme(current));

  const handleLogout = () => {
    logout();
    routerNavigate("/login", { replace: true });
  };

  const userMenuItems: MenuItem[] = [
    {
      label: theme === "dark" ? "Tema claro" : "Tema escuro",
      icon: theme === "dark" ? "pi pi-sun" : "pi pi-moon",
      command: handleToggleTheme,
    },
    { label: "Sair", icon: "pi pi-sign-out", command: handleLogout },
  ];

  const activeGroupLabel = [...navigation, ...secondaryNavigation].find(
    (group) =>
      group.items.some((item) => item.route === activeRoute),
  )?.label;

  const navigate = (route: string) => onNavigate(route);

  const renderNavItem = (item: NavItem, childClass = "") => (
    <button
      key={item.route}
      className={`layout-menu-item ${childClass} ${item.route === activeRoute ? "active" : ""}`}
      onClick={() => navigate(item.route)}
      title={item.label}
    >
      <i className={item.icon} />
      <span>{item.label}</span>
    </button>
  );

  const renderNavGroup = (group: NavGroup) => {
    const expanded =
      openGroup === null
        ? group.label === activeGroupLabel
        : openGroup === group.label;
    const active = group.items.some((item) => item.route === activeRoute);

    return (
      <div key={group.label} className="layout-menu-category">
        <button
          className={`layout-menu-item ${active ? "active" : ""} ${expanded ? "expanded" : ""}`}
          aria-expanded={expanded}
          onClick={() => {
            if (collapsed) {
              onToggleCollapse();
              setOpenGroup(group.label);
              return;
            }
            const isExpanded =
              openGroup === null
                ? group.label === activeGroupLabel
                : openGroup === group.label;
            setOpenGroup(isExpanded ? "none" : group.label);
          }}
          title={group.label}
        >
          <i className={group.icon} />
          <span>{group.label}</span>
          <i className="pi pi-angle-down layout-menu-arrow" />
        </button>
        {expanded && (
          <div className="layout-menu-submenu">
            {group.items.map((item) => renderNavItem(item))}
          </div>
        )}
      </div>
    );
  };

  return (
    <>
      <div className="layout-sidebar-logo">
        <Logo size={22} />
        <span>AEI Admin</span>
        <button
          className="layout-sidebar-toggle"
          onClick={onToggleCollapse}
          aria-label={collapsed ? "Expandir" : "Recolher"}
        >
          <i className={`pi ${collapsed ? "pi-angle-right" : "pi-angle-left"}`} />
        </button>
        <button
          className="layout-sidebar-close"
          onClick={onCloseMobile}
          aria-label="Fechar menu"
        >
          <i className="pi pi-times" />
        </button>
      </div>

      <nav className="layout-menu" aria-label="Navegação principal">
        {navigation.map(renderNavGroup)}
        <div className="layout-menu-divider" />
        {secondaryNavigation.map(renderNavGroup)}
      </nav>

      <div className="layout-sidebar-footer">
        <div className="layout-user-card">
          <button
            className="layout-user-info"
            onClick={(e) => {
              userMenuRef.current?.toggle(e);
              setUserMenuOpen(!userMenuOpen);
            }}
            title={`${displayName} — ${roleLabel} (opções da conta)`}
          >
            <div className="layout-user-avatar">{initials}</div>
            <div className="layout-user-details">
              <span className="layout-user-name">{displayName}</span>
              <span className="layout-user-role">{roleLabel}</span>
            </div>
            <i className={`pi pi-angle-down ${userMenuOpen ? "pi-angle-up" : ""}`} />
          </button>
          <Menu
            ref={userMenuRef}
            model={userMenuItems}
            popup
            onHide={() => setUserMenuOpen(false)}
          />
        </div>
      </div>
    </>
  );
}
