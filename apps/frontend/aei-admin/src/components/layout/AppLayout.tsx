import { useCallback, useEffect, useRef, useState, type ReactNode } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import { labelForRoute } from "../../nav";
import { LayoutProvider, useLayoutContext } from "./LayoutContext";
import { AppTopbar, type AppTopbarRef } from "./AppTopbar";
import { AppSidebar } from "./AppSidebar";
import { AppFooter } from "./AppFooter";
import { AppBottomNav } from "./AppBottomNav";

const TABS_KEY = "aei-admin.tabs";

function readTabs(): string[] {
  try {
    const raw = localStorage.getItem(TABS_KEY);
    const parsed: unknown = raw ? JSON.parse(raw) : [];
    return Array.isArray(parsed) ? parsed.filter((v) => typeof v === "string") : [];
  } catch {
    return [];
  }
}

/**
 * Shell administrativo — mesma estrutura Sakai da referência
 * (topbar + sidebar + main + footer + bottom nav + mask), sem redux:
 * o estado vive aqui e o router é o do próprio app (basename /admin).
 */
export function AppLayout({ children }: { children: ReactNode }) {
  const { layoutConfig } = useLayoutContext();
  const navigate = useNavigate();
  const location = useLocation();
  const activeRoute = location.pathname === "" ? "/" : location.pathname;

  const topbarRef = useRef<AppTopbarRef>(null);
  const sidebarRef = useRef<HTMLDivElement>(null);

  const [mobileOpen, setMobileOpen] = useState(false);
  const [sidebarCollapsed, setSidebarCollapsed] = useState(() => {
    try {
      return localStorage.getItem("aei-admin.sidebar") === "collapsed";
    } catch {
      return false;
    }
  });
  const [recentTabs, setRecentTabs] = useState<string[]>(readTabs);

  const closeMobileMenu = useCallback(() => setMobileOpen(false), []);

  const persistTabs = useCallback((tabs: string[]) => {
    setRecentTabs(tabs);
    try {
      localStorage.setItem(TABS_KEY, JSON.stringify(tabs));
    } catch {
      // sem persistência a aba vive só na sessão
    }
  }, []);

  const addRecentTab = useCallback(
    (route: string) => {
      if (route === "/" || route === "/login") return;
      setRecentTabs((current) => {
        if (current.includes(route)) return current;
        const next = [...current, route].slice(-8);
        try {
          localStorage.setItem(TABS_KEY, JSON.stringify(next));
        } catch {
          // ignora
        }
        return next;
      });
    },
    [],
  );

  const removeRecentTab = useCallback(
    (tab: string) => {
      persistTabs(recentTabs.filter((route) => route !== tab));
    },
    [persistTabs, recentTabs],
  );

  const toggleSidebar = useCallback(() => {
    setSidebarCollapsed((current) => {
      const next = !current;
      try {
        localStorage.setItem("aei-admin.sidebar", next ? "collapsed" : "expanded");
      } catch {
        // ignora
      }
      return next;
    });
  }, []);

  const handleNavigate = useCallback(
    (route: string) => {
      navigate(route);
      addRecentTab(route);
      closeMobileMenu();
    },
    [addRecentTab, closeMobileMenu, navigate],
  );

  // Sakai: clique fora fecha o drawer; Escape também.
  useEffect(() => {
    if (!mobileOpen) return;

    const handleOutsideClick = (event: MouseEvent) => {
      const target = event.target as Element | null;
      const isOutsideClicked = !(
        sidebarRef.current?.isSameNode(target as Node) ||
        sidebarRef.current?.contains(target as Node) ||
        topbarRef.current?.menubutton?.isSameNode(target as Node) ||
        topbarRef.current?.menubutton?.contains(target as Node) ||
        target?.closest?.(".layout-bottomnav")
      );
      if (isOutsideClicked) closeMobileMenu();
    };
    const handleEscape = (event: KeyboardEvent) => {
      if (event.key === "Escape") closeMobileMenu();
    };
    document.addEventListener("click", handleOutsideClick);
    document.addEventListener("keydown", handleEscape);
    return () => {
      document.removeEventListener("click", handleOutsideClick);
      document.removeEventListener("keydown", handleEscape);
    };
  }, [closeMobileMenu, mobileOpen]);

  // Bloqueia o scroll do body apenas no mobile (drawer aberto).
  useEffect(() => {
    if (!mobileOpen) return;
    const desktop = window.matchMedia?.("(min-width: 992px)");
    if (desktop?.matches) return;
    document.body.classList.add("blocked-scroll");
    return () => document.body.classList.remove("blocked-scroll");
  }, [mobileOpen]);

  // Viewport cresceu para desktop → drawer não pode ficar aberto.
  useEffect(() => {
    const desktop = window.matchMedia?.("(min-width: 992px)");
    if (!desktop) return;
    const handleChange = (event: MediaQueryListEvent) => {
      if (event.matches) closeMobileMenu();
    };
    desktop.addEventListener("change", handleChange);
    return () => desktop.removeEventListener("change", handleChange);
  }, [closeMobileMenu]);

  const containerClass = `layout-wrapper ${
    layoutConfig.menuMode === "overlay" ? "layout-overlay" : "layout-static"
  } ${mobileOpen ? "layout-mobile-active" : ""}`;

  const sidebarClass = `layout-sidebar ${sidebarCollapsed ? "collapsed" : ""} ${
    mobileOpen ? "mobile-open" : ""
  }`;

  return (
    <div className={containerClass}>
      <AppTopbar
        ref={topbarRef}
        onMenuButtonClick={() => setMobileOpen((open) => !open)}
        activeRoute={activeRoute}
        mobileMenuOpen={mobileOpen}
      />
      <div ref={sidebarRef} id="app-sidebar" className={sidebarClass}>
        <AppSidebar
          activeRoute={activeRoute}
          onNavigate={handleNavigate}
          collapsed={sidebarCollapsed}
          onToggleCollapse={toggleSidebar}
          onCloseMobile={() => setMobileOpen(false)}
        />
      </div>
      <div className="layout-main-container">
        <div className="layout-main">
          {recentTabs.length > 0 && (
            <div className="layout-tabs-bar">
              {recentTabs.map((route) => (
                <div
                  key={route}
                  className={`layout-tab ${activeRoute === route ? "active" : ""}`}
                >
                  <button
                    className="layout-tab-main"
                    aria-current={activeRoute === route ? "page" : undefined}
                    onClick={() => handleNavigate(route)}
                  >
                    <span>{labelForRoute(route)}</span>
                  </button>
                  <button
                    className="layout-tab-close"
                    onClick={() => removeRecentTab(route)}
                    aria-label={`Fechar ${labelForRoute(route)}`}
                  >
                    <i className="pi pi-times" />
                  </button>
                </div>
              ))}
            </div>
          )}
          {children}
        </div>
        <AppFooter />
      </div>
      <div className="layout-mask" onClick={closeMobileMenu} aria-hidden="true" />
      <AppBottomNav
        activeRoute={activeRoute}
        onNavigate={handleNavigate}
        mobileOpen={mobileOpen}
        onToggleMenu={() => setMobileOpen((open) => !open)}
      />
    </div>
  );
}

/** LayoutProvider re-exportado para o router envolver o shell. */
export function AdminShell({ children }: { children: ReactNode }) {
  return (
    <LayoutProvider>
      <AppLayout>{children}</AppLayout>
    </LayoutProvider>
  );
}
