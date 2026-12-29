import {
  useCallback,
  useEffect,
  useRef,
  useState,
  forwardRef,
  useImperativeHandle,
} from "react";
import { useNavigate } from "react-router-dom";
import { Menu } from "primereact/menu";
import type { MenuItem } from "primereact/menuitem";
import { useAuth } from "../../auth";
import { readStoredTheme, toggleTheme, type Theme } from "../../theme";
import { labelForRoute, searchNav, type NavItem } from "../../nav";

export interface AppTopbarRef {
  menubutton: HTMLButtonElement | null;
  topbarmenu: HTMLDivElement | null;
  topbarmenubutton: HTMLButtonElement | null;
}

interface AppTopbarProps {
  onMenuButtonClick: () => void;
  activeRoute: string;
  mobileMenuOpen: boolean;
}

export const AppTopbar = forwardRef<AppTopbarRef, AppTopbarProps>(
  ({ onMenuButtonClick, activeRoute, mobileMenuOpen }, ref) => {
    const routerNavigate = useNavigate();
    const { user, logout } = useAuth();
    const displayName = user?.fullName?.trim() || user?.email || "—";
    const initials =
      displayName
        .split(" ")
        .filter(Boolean)
        .slice(0, 2)
        .map((part) => part[0]?.toUpperCase() ?? "")
        .join("") || "AE";

    const [signingOut, setSigningOut] = useState(false);
    const [theme, setTheme] = useState<Theme>(readStoredTheme);
    const [refreshing, setRefreshing] = useState(false);

    const [searchTerm, setSearchTerm] = useState("");
    const [searchOpen, setSearchOpen] = useState(false);

    const menubuttonRef = useRef<HTMLButtonElement>(null);
    const topbarmenuRef = useRef<HTMLDivElement>(null);
    const topbarmenubuttonRef = useRef<HTMLButtonElement>(null);
    const topbarUserMenuRef = useRef<Menu>(null);
    const [topbarMenuOpen, setTopbarMenuOpen] = useState(false);

    useImperativeHandle(ref, () => ({
      menubutton: menubuttonRef.current,
      topbarmenu: topbarmenuRef.current,
      topbarmenubutton: topbarmenubuttonRef.current,
    }));

    const handleToggleTheme = useCallback(() => {
      setTheme((current) => toggleTheme(current));
    }, []);

    const handleLogout = useCallback(async () => {
      setSigningOut(true);
      try {
        logout();
        routerNavigate("/login", { replace: true });
      } finally {
        setSigningOut(false);
      }
    }, [logout, routerNavigate]);

    const userMenuItems: MenuItem[] = [
      {
        label: theme === "dark" ? "Tema claro" : "Tema escuro",
        icon: theme === "dark" ? "pi pi-sun" : "pi pi-moon",
        command: handleToggleTheme,
      },
      {
        label: signingOut ? "Saindo…" : "Sair",
        icon: "pi pi-sign-out",
        disabled: signingOut,
        command: handleLogout,
      },
    ];

    const handleRefresh = useCallback(() => {
      setRefreshing(true);
      window.dispatchEvent(new Event("aei-admin:refresh"));
      setTimeout(() => setRefreshing(false), 400);
    }, []);

    // Resultados da busca: só os itens do menu (navegação do admin).
    const results: NavItem[] = searchNav(searchTerm);

    // Fecha o dropdown ao trocar de rota (navegação por qualquer origem).
    useEffect(() => {
      setSearchOpen(false);
      setSearchTerm("");
    }, [activeRoute]);

    const goToResult = (item: NavItem) => {
      setSearchOpen(false);
      setSearchTerm("");
      routerNavigate(item.route);
    };

    return (
      <header className="layout-topbar">
        <button
          ref={menubuttonRef}
          type="button"
          className="p-link layout-menu-button"
          onClick={onMenuButtonClick}
          aria-label="Abrir menu"
          aria-expanded={mobileMenuOpen}
          aria-controls="app-sidebar"
        >
          <i className="pi pi-bars" />
        </button>

        <div className="layout-topbar-breadcrumb">
          <span className="layout-topbar-brand">AEI Admin</span>
          <i
            className="pi pi-angle-right layout-topbar-crumb-sep"
            style={{ fontSize: 8 }}
          />{" "}
          <span className="layout-topbar-title">{labelForRoute(activeRoute)}</span>
        </div>

        <div className="layout-topbar-actions">
          <div className="layout-topbar-search" style={{ position: "relative" }}>
            <i className="pi pi-search" />
            <input
              type="text"
              placeholder="Pesquisar…"
              aria-label="Pesquisar no menu do admin"
              value={searchTerm}
              onChange={(event) => {
                setSearchTerm(event.target.value);
                setSearchOpen(true);
              }}
              onFocus={() => setSearchOpen(true)}
              onKeyDown={(event) => {
                if (event.key === "Escape") setSearchOpen(false);
              }}
              onBlur={() => setSearchOpen(false)}
            />
            {searchOpen && searchTerm.trim() !== "" && (
              <div
                onMouseDown={(event) => event.preventDefault()}
                style={{
                  position: "absolute",
                  top: "calc(100% + 6px)",
                  right: 0,
                  width: 300,
                  maxHeight: 380,
                  overflowY: "auto",
                  background: "var(--uni-dropdown-bg)",
                  border: "1px solid var(--uni-border)",
                  borderRadius: 8,
                  boxShadow: "0 8px 24px rgba(0,0,0,0.12)",
                  zIndex: 60,
                  padding: 6,
                }}
              >
                {results.length === 0 && (
                  <div
                    style={{
                      padding: "10px",
                      fontSize: 12,
                      color: "var(--uni-text-muted)",
                    }}
                  >
                    Nada encontrado para "{searchTerm.trim()}".
                  </div>
                )}
                {results.map((item) => (
                  <button
                    key={item.route}
                    type="button"
                    onClick={() => goToResult(item)}
                    style={{
                      display: "flex",
                      alignItems: "center",
                      gap: 8,
                      width: "100%",
                      padding: "7px 8px",
                      border: "none",
                      borderRadius: 6,
                      background: "transparent",
                      textAlign: "left",
                      cursor: "pointer",
                      fontSize: 12,
                      fontWeight: 500,
                      color: "var(--uni-text)",
                    }}
                    onMouseEnter={(event) => {
                      event.currentTarget.style.background =
                        "var(--uni-dropdown-hover)";
                    }}
                    onMouseLeave={(event) => {
                      event.currentTarget.style.background = "transparent";
                    }}
                  >
                    <i
                      className={item.icon}
                      style={{ color: "var(--uni-accent)", width: 16 }}
                    />
                    <span>{item.label}</span>
                  </button>
                ))}
              </div>
            )}
          </div>

          <button
            className="layout-topbar-icon layout-topbar-hide-sm"
            title="Atualizar"
            onClick={handleRefresh}
          >
            <i className={`pi ${refreshing ? "pi-spin pi-refresh" : "pi-refresh"}`} />
          </button>

          <button
            ref={topbarmenubuttonRef}
            className="layout-topbar-profile"
            title={displayName}
            aria-label={`Opções de ${displayName}`}
            aria-haspopup="menu"
            aria-expanded={topbarMenuOpen}
            onClick={(event) => topbarUserMenuRef.current?.toggle(event)}
          >
            {initials}
          </button>

          <Menu
            ref={topbarUserMenuRef}
            model={userMenuItems}
            popup
            aria-label="Opções da conta"
            onShow={() => setTopbarMenuOpen(true)}
            onHide={() => setTopbarMenuOpen(false)}
          />
        </div>
      </header>
    );
  },
);

AppTopbar.displayName = "AppTopbar";
