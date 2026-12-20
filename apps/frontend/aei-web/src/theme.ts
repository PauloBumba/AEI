/* AEI design system — híbrido: institucional claro + painéis analíticos escuros
   Tokens aprovados em docs/product/VISUAL_DIRECTION.md §1.3 (P1, 2026-12-20) */

/* Camada analítica escura — painéis, dashboards, mapas, gráficos */
export const C = {
  bg: "#0B2545", // azul profundo
  panel: "rgba(255,255,255,0.045)",
  border: "rgba(255,255,255,0.10)",
  borderStrong: "rgba(255,255,255,0.18)",
  text: "#E9EEF5",
  muted: "#9DB0C8",
  faint: "#8296B3",
  accent: "#C9A227", // dourado discreto — nunca cor de dados
  accentDim: "rgba(201,162,39,0.14)",
  green: "#1B998B", // verde de dados
  red: "#F47067",
  blue: "#58A6FF",
};

/* Camada institucional clara — páginas públicas, texto, metodologia */
export const L = {
  bg: "#F4F6F8", // cinza claro
  surface: "#FFFFFF", // branco
  text: "#0B2545",
  muted: "#4A5A70",
  faint: "#5E6B7E",
  border: "#E2E7ED",
  borderStrong: "#C9D2DC",
  blue: "#1D4E89", // azul institucional
  blueSoft: "rgba(29,84,137,0.08)",
  gold: "#C9A227",
  green: "#157F72", // AA sobre claro
  red: "#C0392B",
  demo: "#9C6B1F", // marcação de dados fictícios
};

export const card: React.CSSProperties = {
  background: C.panel, border: `1px solid ${C.border}`, borderRadius: 14,
  padding: "1.1rem 1.3rem",
};
export const cardL: React.CSSProperties = {
  background: L.surface, border: `1px solid ${L.border}`, borderRadius: 12,
  padding: "1.1rem 1.3rem",
};
export const micro: React.CSSProperties = {
  fontSize: "0.68rem", letterSpacing: "0.12em", textTransform: "uppercase",
  color: C.muted, fontWeight: 600,
};
export const microL: React.CSSProperties = { ...micro, color: L.muted };
export const th: React.CSSProperties = {
  ...micro, textAlign: "left", padding: "0 0.7rem 0.55rem 0",
  borderBottom: `1px solid ${C.borderStrong}`,
};
export const td: React.CSSProperties = {
  padding: "0.55rem 0.7rem 0.55rem 0", borderBottom: `1px solid ${C.border}`,
  fontSize: "0.88rem", verticalAlign: "middle",
};
export const table: React.CSSProperties = { borderCollapse: "collapse", width: "100%" };
/* Tabela sobre superfície clara */
export const thL: React.CSSProperties = {
  ...microL, textAlign: "left", padding: "0 0.7rem 0.55rem 0",
  borderBottom: `1px solid ${L.borderStrong}`,
};
export const tdL: React.CSSProperties = {
  padding: "0.55rem 0.7rem 0.55rem 0", borderBottom: `1px solid ${L.border}`,
  fontSize: "0.88rem", verticalAlign: "middle", color: L.text,
};
/* Painel analítico escuro — blocos de dado sobre página clara */
export const panelDark: React.CSSProperties = {
  background: C.bg, border: `1px solid ${C.border}`, borderRadius: 14,
  padding: "1.2rem 1.4rem",
};
/* Página escura (camada analítica / páginas ainda não migradas) */
export const page: React.CSSProperties = {
  fontFamily: "'Inter', system-ui, -apple-system, sans-serif",
  background: `radial-gradient(1200px 600px at 80% -10%, rgba(29,84,137,0.35), transparent 60%), ${C.bg}`,
  color: C.text, minHeight: "100vh",
};
/* Página clara (camada institucional) */
export const pageLight: React.CSSProperties = {
  fontFamily: "'Inter', system-ui, -apple-system, sans-serif",
  background: L.bg, color: L.text, minHeight: "100vh",
};
export const wrap: React.CSSProperties = { maxWidth: 1180, margin: "0 auto", padding: "1.8rem 2.2rem 4rem" };
export const fmt = (n: number) => n.toLocaleString("pt-AO");
export const sent = (s: number | null) =>
  s == null ? "—" : `${s > 0 ? "+" : ""}${s.toFixed(2)}`;

export type LoadState = "loading" | "ok" | "empty" | "error";

export async function api<T>(path: string): Promise<T | null> {
  try {
    const r = await fetch(`${import.meta.env.VITE_API_URL ?? "http://localhost:5000"}${path}`);
    return r.ok ? await r.json() : null;
  } catch { return null; }
}

export const today = () => new Date().toLocaleDateString("pt-PT");
