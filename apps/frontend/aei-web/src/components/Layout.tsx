import { NavLink, Outlet } from "react-router-dom";
import { C, micro } from "../theme";

const NAV = [
  { to: "/", label: "Início", end: true },
  { to: "/historia", label: "História" },
  { to: "/eleicoes", label: "Eleições" },
  { to: "/resultados", label: "Resultados" },
  { to: "/2027", label: "2027" },
  { to: "/pesquisas", label: "Pesquisas" },
  { to: "/fontes", label: "Fontes" },
  { to: "/metodologia", label: "Metodologia" },
  { to: "/research", label: "Research" },
];

export default function Layout() {
  return (
    <div style={{ fontFamily: "'Inter', system-ui, sans-serif", background: C.bg, color: C.text, minHeight: "100vh" }}>
      <header style={{
        display: "flex", alignItems: "center", justifyContent: "space-between",
        padding: "0.9rem 2rem", borderBottom: `1px solid ${C.border}`,
        position: "sticky", top: 0, background: "rgba(7,9,13,0.85)", backdropFilter: "blur(12px)", zIndex: 10,
      }}>
        <div style={{ display: "flex", alignItems: "center", gap: "0.8rem" }}>
          <div style={{
            width: 32, height: 32, borderRadius: 9,
            background: `linear-gradient(135deg, ${C.accent}, #b8860b)`,
            display: "grid", placeItems: "center", fontWeight: 800, fontSize: "0.8rem", color: "#1a1405",
          }}>AE</div>
          <div>
            <div style={{ fontWeight: 700, fontSize: "0.9rem" }}>Angola Election Intelligence</div>
            <div style={{ ...micro, color: C.faint }}>ciclo 2027 · dados com fonte e incerteza</div>
          </div>
        </div>
        <nav style={{ display: "flex", gap: "0.25rem", flexWrap: "wrap" }}>
          {NAV.map(n => (
            <NavLink key={n.to} to={n.to} end={n.end} style={({ isActive }) => ({
              ...micro, padding: "0.4rem 0.75rem", borderRadius: 8, textDecoration: "none",
              color: isActive ? C.accent : C.muted,
              background: isActive ? C.accentDim : "transparent",
            })}>{n.label}</NavLink>
          ))}
        </nav>
      </header>
      <Outlet />
      <footer style={{ ...micro, textAlign: "center", padding: "2rem", color: C.faint }}>
        AEI · saber · medir · prever — com fonte, com incerteza, para todos
      </footer>
    </div>
  );
}
