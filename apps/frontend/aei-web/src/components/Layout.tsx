import { NavLink, Link, Outlet } from "react-router-dom";
import { L, microL, today } from "../theme";

const NAV = [
  { to: "/", label: "Início", end: true },
  { to: "/eleicoes", label: "Eleições" },
  { to: "/geografia", label: "Províncias" },
  { to: "/2027/sinais", label: "Redes sociais" },
  { to: "/indicadores", label: "Análises" },
  { to: "/metodologia", label: "Metodologia" },
];

const FOOTER_LINKS = [
  { to: "/historia", label: "História" },
  { to: "/resultados", label: "Resultados" },
  { to: "/2027", label: "Ciclo 2027" },
  { to: "/pesquisas", label: "Pesquisas" },
  { to: "/previsoes", label: "Previsões" },
  { to: "/documentos", label: "Documentos" },
  { to: "/fontes", label: "Fontes" },
  { to: "/research", label: "Research Desk" },
  { to: "/sobre", label: "Sobre" },
];

export default function Layout() {
  return (
    <div style={{ fontFamily: "'Inter', system-ui, sans-serif", background: L.bg, color: L.text, minHeight: "100vh" }}>
      <header style={{
        display: "flex", alignItems: "center", justifyContent: "space-between",
        gap: "0.8rem 1.5rem", flexWrap: "wrap",
        padding: "0.75rem 1.5rem", borderBottom: `1px solid ${L.border}`,
        position: "sticky", top: 0, background: "rgba(255,255,255,0.94)",
        backdropFilter: "blur(12px)", zIndex: 10,
      }}>
        <Link to="/" style={{ display: "flex", alignItems: "center", gap: "0.7rem", textDecoration: "none", color: L.text }}>
          <div style={{
            width: 34, height: 34, borderRadius: 8, background: L.blue,
            display: "grid", placeItems: "center", fontWeight: 800, fontSize: "0.72rem",
            color: "#FFFFFF", letterSpacing: "0.04em",
          }}>AEI</div>
          <div>
            <div style={{ fontWeight: 700, fontSize: "0.9rem", lineHeight: 1.2 }}>Angola Election Intelligence</div>
            <div style={{ ...microL, color: L.faint, letterSpacing: "0.06em" }}>
              Observatório de dados e inteligência eleitoral de Angola
            </div>
          </div>
        </Link>
        <nav aria-label="Navegação principal" style={{ display: "flex", gap: "0.2rem", flexWrap: "wrap" }}>
          {NAV.map(n => (
            <NavLink key={n.to} to={n.to} end={n.end} style={({ isActive }) => ({
              ...microL, padding: "0.45rem 0.75rem", borderRadius: 8, textDecoration: "none",
              color: isActive ? L.blue : L.muted,
              background: isActive ? L.blueSoft : "transparent",
            })}>{n.label}</NavLink>
          ))}
        </nav>
      </header>

      <Outlet />

      <footer style={{
        borderTop: `1px solid ${L.border}`, background: L.surface,
        padding: "1.8rem 1.5rem 2.2rem", color: L.muted,
      }}>
        <div style={{ maxWidth: 1180, margin: "0 auto" }}>
          <nav aria-label="Secundária" style={{ display: "flex", gap: "0.4rem 1.2rem", flexWrap: "wrap", marginBottom: "1rem" }}>
            {FOOTER_LINKS.map(n => (
              <Link key={n.to} to={n.to} style={{
                ...microL, color: L.muted, textDecoration: "none",
              }}>{n.label}</Link>
            ))}
          </nav>
          <p style={{ fontSize: "0.78rem", lineHeight: 1.7, color: L.faint, maxWidth: 760 }}>
            <strong style={{ color: L.muted }}>AEI — Angola Election Intelligence.</strong> Plataforma pública de
            observatório de dados eleitorais: todas as áreas acessíveis sem conta ou login, com fonte identificável,
            período e data de atualização em cada indicador. Métricas de atenção pública não representam a população
            e não são intenção de voto; estimativas exibem metodologia e incerteza.
          </p>
          <p style={{ ...microL, color: L.faint, marginTop: "0.9rem" }}>
            Portal atualizado em {today()} · saber · medir · prever — com fonte, com incerteza, para todos
          </p>
        </div>
      </footer>
    </div>
  );
}
