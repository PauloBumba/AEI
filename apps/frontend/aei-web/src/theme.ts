/* AEI design system — estilo UniFi dark + acento dourado
   Todos os tokens são variáveis CSS definidas em index.css:
   tema escuro por omissão, claro via [data-theme="light"] no <html>. */

/* Camada analítica — painéis, dashboards, mapas, gráficos */
export const C = {
  bg: "var(--aei-bg)",
  panel: "var(--aei-surface)",
  border: "var(--aei-border)",
  borderStrong: "var(--aei-border-strong)",
  text: "var(--aei-text)",
  muted: "var(--aei-muted)",
  faint: "var(--aei-faint)",
  accent: "var(--aei-accent)", // dourado UniFi — nunca cor de dados
  accentDim: "var(--aei-accent-soft)",
  green: "var(--aei-green)",
  red: "var(--aei-red)",
  blue: "var(--aei-blue)",
};

/* Superfície institucional — páginas, cabeçalho, rodapé, texto */
export const L = {
  bg: "var(--aei-bg)",
  surface: "var(--aei-surface)",
  text: "var(--aei-text)",
  muted: "var(--aei-muted)",
  faint: "var(--aei-faint)",
  border: "var(--aei-border)",
  borderStrong: "var(--aei-border-strong)",
  blue: "var(--aei-accent-text)", // acento ativo (navegação, links)
  blueSoft: "var(--aei-accent-soft)",
  gold: "var(--aei-accent)",
  green: "var(--aei-green)",
  red: "var(--aei-red)",
  demo: "var(--aei-accent)",
};

/* Lê uma variável CSS resolvida (necessário para chart.js, que não resolve var()) */
export const cssVar = (name: string, fallback = "") =>
  (getComputedStyle(document.documentElement).getPropertyValue(name) || fallback).trim();

export const card: React.CSSProperties = {
  background: "var(--aei-surface)", border: "1px solid var(--aei-border)", borderRadius: 14,
  padding: "1.1rem 1.3rem",
};
export const cardL: React.CSSProperties = {
  background: "var(--aei-surface)", border: "1px solid var(--aei-border)", borderRadius: 12,
  padding: "1.1rem 1.3rem",
};
export const micro: React.CSSProperties = {
  fontSize: "0.66rem", letterSpacing: "0.12em", textTransform: "uppercase",
  color: "var(--aei-muted)", fontWeight: 600,
};
export const microL: React.CSSProperties = { ...micro, color: "var(--aei-muted)" };
export const th: React.CSSProperties = {
  ...micro, textAlign: "left", padding: "0 0.7rem 0.55rem 0",
  borderBottom: "1px solid var(--aei-border-strong)",
};
export const td: React.CSSProperties = {
  padding: "0.55rem 0.7rem 0.55rem 0", borderBottom: "1px solid var(--aei-border)",
  fontSize: "0.88rem", verticalAlign: "middle", color: "var(--aei-text)",
};
export const table: React.CSSProperties = { borderCollapse: "collapse", width: "100%" };
export const thL: React.CSSProperties = { ...th };
export const tdL: React.CSSProperties = { ...td };
/* Painel analítico — bloco de dado elevado sobre a página */
export const panelDark: React.CSSProperties = {
  background: "var(--aei-surface)", border: "1px solid var(--aei-border)", borderRadius: 14,
  padding: "1.2rem 1.4rem", color: "var(--aei-text)",
};
export const page: React.CSSProperties = {
  fontFamily: "'Inter', system-ui, -apple-system, sans-serif",
  background: "var(--aei-page)", color: "var(--aei-text)", flex: "1 0 auto",
};
export const pageLight: React.CSSProperties = page;
export const wrap: React.CSSProperties = { maxWidth: 1180, margin: "0 auto", padding: "2rem 2.2rem 4rem" };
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
