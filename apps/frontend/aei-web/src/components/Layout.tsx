import { useEffect, useState } from "react";
import { NavLink, Link, Outlet } from "react-router-dom";
import { L, microL, today, api } from "../theme";
import BuscaGlobal from "./BuscaGlobal";

const NAV = [
  { to: "/", label: "Início", icon: "pi pi-home", end: true },
  { to: "/eleicoes", label: "Eleições", icon: "pi pi-calendar" },
  { to: "/geografia", label: "Províncias", icon: "pi pi-map" },
  { to: "/2027/sinais", label: "Redes Sociais", icon: "pi pi-globe" },
  { to: "/indicadores", label: "Análises", icon: "pi pi-chart-bar" },
  { to: "/research", label: "Pesquisa", icon: "pi pi-search" },
  { to: "/previsoes", label: "Previsões", icon: "pi pi-chart-line" },
  { to: "/documentos", label: "Relatórios", icon: "pi pi-file" },
  { to: "/sobre", label: "Sobre", icon: "pi pi-info-circle" },
];

const FOOTER_COL1 = [
  { to: "/historia", label: "História eleitoral" },
  { to: "/eleicoes", label: "Eleições e ciclos" },
  { to: "/resultados", label: "Resultados oficiais" },
  { to: "/partidos", label: "Partidos" },
  { to: "/candidatos", label: "Candidatos" },
  { to: "/geografia", label: "Províncias e território" },
];
const FOOTER_COL2 = [
  { to: "/indicadores", label: "Análises e indicadores" },
  { to: "/pesquisas", label: "Pesquisas e sondagens" },
  { to: "/previsoes", label: "Previsões e cenários" },
  { to: "/2027", label: "Ciclo eleitoral 2027" },
  { to: "/research", label: "AI Research Desk" },
  { to: "/documentos", label: "Documentos e relatórios" },
];
const FOOTER_COL3 = [
  { to: "/sobre", label: "Sobre o AEI" },
  { to: "/metodologia", label: "Metodologia" },
  { to: "/fontes", label: "Fontes e limitações" },
  { to: "/acontecimentos", label: "Acontecimentos" },
  { to: "/2027/sinais", label: "Sinais de atenção" },
];

type Theme = "dark" | "light";

export default function Layout() {
  const [theme, setTheme] = useState<Theme>(() => {
    const q = new URLSearchParams(window.location.search).get("theme");
    if (q === "light" || q === "dark") return q;
    return localStorage.getItem("aei-theme") === "light" ? "light" : "dark";
  });
  const [apiOk, setApiOk] = useState<boolean | null>(null);
  const [navOpen, setNavOpen] = useState(false);
  const closeNav = () => setNavOpen(false);

  useEffect(() => {
    document.documentElement.setAttribute("data-theme", theme);
    localStorage.setItem("aei-theme", theme);
  }, [theme]);

  useEffect(() => {
    let alive = true;
    api<{ status: string }>("/api/status").then((s) => { if (alive) setApiOk(s?.status === "ok"); });
    return () => { alive = false; };
  }, []);

  return (
    <div style={{ fontFamily: "'Inter', system-ui, sans-serif", background: "var(--aei-page)", color: L.text, minHeight: "100vh", display: "flex", flexDirection: "column" }}>
      <a href="#conteudo" className="aei-skip">Saltar para o conteúdo</a>
      <header style={{
        borderBottom: "1px solid var(--aei-border)",
        position: "sticky", top: 0, background: "color-mix(in srgb, var(--aei-bg) 92%, transparent)",
        backdropFilter: "blur(12px)", zIndex: 10,
      }}>
        <div className="flex flex-wrap align-items-center justify-content-between gap-2"
          style={{ padding: "0.65rem 1.5rem", maxWidth: 1280, margin: "0 auto", position: "relative" }}>
          <Link to="/" className="flex align-items-center gap-2.5" style={{ textDecoration: "none", color: L.text }}>
            <span aria-hidden style={{
              width: 38, height: 38, borderRadius: 10, flex: "none",
              background: "linear-gradient(135deg, #e8b93e, #b8860b)",
              display: "grid", placeItems: "center", fontWeight: 800, fontSize: "0.78rem",
              color: "#1a1405", letterSpacing: "0.05em",
              boxShadow: "0 6px 18px rgba(232,185,62,0.25)",
            }}>AEI</span>
            <span>
              <span style={{ display: "block", fontWeight: 760, fontSize: "0.95rem", lineHeight: 1.15, letterSpacing: "-0.015em" }}>
                Angola Election Intelligence
              </span>
              <span style={{ ...microL, color: L.faint, letterSpacing: "0.08em", fontSize: "0.6rem" }}>
                OBSERVATÓRIO · SABER · MEDIR · PREVER
              </span>
            </span>
          </Link>

          <div className="flex align-items-center gap-2">
            <button
              type="button"
              className="aei-nav-toggle"
              aria-expanded={navOpen}
              aria-controls="nav-principal"
              aria-label={navOpen ? "Fechar menu de navegação" : "Abrir menu de navegação"}
              onClick={() => setNavOpen(!navOpen)}
            >
              <i className={navOpen ? "pi pi-times" : "pi pi-bars"} aria-hidden />
            </button>

            <nav id="nav-principal" aria-label="Navegação principal" className="aei-nav-panel" data-open={navOpen}>
              {NAV.map((n) => (
                <NavLink key={n.to} to={n.to} end={n.end} onClick={closeNav} className={({ isActive }) => isActive ? "aei-nav-link active" : "aei-nav-link"}>
                  <i className={n.icon} style={{ fontSize: "0.9rem" }} aria-hidden />
                  {n.label}
                </NavLink>
              ))}
            </nav>

            <BuscaGlobal />

            <button
              type="button"
              className="aei-iconbtn"
              aria-label={theme === "dark" ? "Mudar para tema claro" : "Mudar para tema escuro"}
              title={theme === "dark" ? "Tema claro" : "Tema escuro"}
              onClick={() => setTheme(theme === "dark" ? "light" : "dark")}
            >
              <i className={theme === "dark" ? "pi pi-sun" : "pi pi-moon"} aria-hidden />
            </button>
          </div>
        </div>
      </header>

      <div id="conteudo" tabIndex={-1} style={{ flex: "1 0 auto", display: "flex", flexDirection: "column" }}>
        <Outlet />
      </div>

      <footer className="aei-footer">
        <div className="aei-footer-grid">
          <div>
            <div className="flex align-items-center gap-2.5">
              <span aria-hidden style={{
                width: 36, height: 36, borderRadius: 9, flex: "none",
                background: "linear-gradient(135deg, #e8b93e, #b8860b)",
                display: "grid", placeItems: "center", fontWeight: 800, fontSize: "0.74rem",
                color: "#1a1405", letterSpacing: "0.05em",
              }}>AEI</span>
              <div>
                <div className="aei-footer-brand-name">Angola Election Intelligence</div>
                <div className="aei-footer-motto">SABER · MEDIR · PREVER</div>
              </div>
            </div>
            <p style={{ fontSize: "0.8rem", lineHeight: 1.7, color: L.faint, marginTop: "1rem", maxWidth: "46ch" }}>
              Plataforma pública de inteligência eleitoral preditiva para o ciclo de 2027. Todas as áreas
              acessíveis sem conta ou login, com fonte identificável, período e data de atualização em cada
              indicador.
            </p>
            <p style={{ fontSize: "0.76rem", lineHeight: 1.7, color: L.faint, marginTop: "0.7rem", maxWidth: "46ch", borderLeft: "2px solid var(--aei-accent)", paddingLeft: "0.7rem" }}>
              Métricas de atenção pública não representam a população e não são intenção de voto; estimativas
              exibem metodologia e incerteza.
            </p>
          </div>

          <nav aria-label="Explorar">
            <div className="aei-footer-coltitle">Explorar</div>
            {FOOTER_COL1.map((n) => <Link key={n.to} to={n.to}>{n.label}</Link>)}
          </nav>

          <nav aria-label="Inteligência">
            <div className="aei-footer-coltitle">Inteligência</div>
            {FOOTER_COL2.map((n) => <Link key={n.to} to={n.to}>{n.label}</Link>)}
            <div className="aei-footer-coltitle" style={{ marginTop: "1.1rem" }}>Transparência</div>
            {FOOTER_COL3.map((n) => <Link key={n.to} to={n.to}>{n.label}</Link>)}
          </nav>
        </div>

        <div className="aei-footer-bottom">
          <p>
            Portal atualizado em {today()} · saber · medir · prever — com fonte, com incerteza, para todos
          </p>
          <p style={{ display: "inline-flex", alignItems: "center", gap: "0.45rem" }}>
            <span style={{
              width: 8, height: 8, borderRadius: "50%", display: "inline-block",
              background: apiOk == null ? "var(--aei-faint)" : apiOk ? "var(--aei-green)" : "var(--aei-red)",
            }} aria-hidden />
            {apiOk == null ? "A verificar API" : apiOk ? "Sistema operacional" : "API indisponível"}
          </p>
        </div>
      </footer>
    </div>
  );
}
