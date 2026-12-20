/* AEI design system — UniFi dark + acento Angola */
export const C = {
  bg: "#07090d",
  panel: "rgba(255,255,255,0.028)",
  border: "rgba(255,255,255,0.07)",
  borderStrong: "rgba(255,255,255,0.12)",
  text: "#eef1f5",
  muted: "#7d8590",
  faint: "#4a515b",
  accent: "#e8b93e",
  accentDim: "rgba(232,185,62,0.14)",
  green: "#3fb950",
  red: "#f47067",
  blue: "#58a6ff",
};
export const card: React.CSSProperties = {
  background: C.panel, border: `1px solid ${C.border}`, borderRadius: 14,
  padding: "1.1rem 1.3rem", backdropFilter: "blur(8px)",
};
export const micro: React.CSSProperties = {
  fontSize: "0.68rem", letterSpacing: "0.12em", textTransform: "uppercase",
  color: C.muted, fontWeight: 600,
};
export const th: React.CSSProperties = {
  ...micro, textAlign: "left", padding: "0 0.7rem 0.55rem 0",
  borderBottom: `1px solid ${C.borderStrong}`,
};
export const td: React.CSSProperties = {
  padding: "0.55rem 0.7rem 0.55rem 0", borderBottom: `1px solid ${C.border}`,
  fontSize: "0.88rem", verticalAlign: "middle",
};
export const table: React.CSSProperties = { borderCollapse: "collapse", width: "100%" };
export const page: React.CSSProperties = {
  fontFamily: "'Inter', system-ui, -apple-system, sans-serif",
  background: `radial-gradient(1200px 600px at 80% -10%, ${C.accentDim}, transparent 60%), ${C.bg}`,
  color: C.text, minHeight: "100vh",
};
export const wrap: React.CSSProperties = { maxWidth: 1180, margin: "0 auto", padding: "1.8rem 2.2rem 4rem" };
export const fmt = (n: number) => n.toLocaleString("pt-AO");
export const sent = (s: number | null) =>
  s == null ? "—" : `${s > 0 ? "+" : ""}${s.toFixed(2)}`;

export async function api<T>(path: string): Promise<T | null> {
  try {
    const r = await fetch(`${import.meta.env.VITE_API_URL ?? "http://localhost:5000"}${path}`);
    return r.ok ? await r.json() : null;
  } catch { return null; }
}
