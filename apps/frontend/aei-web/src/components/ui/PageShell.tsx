import type { ReactNode } from "react";
import { Link } from "react-router-dom";
import { L, pageLight, wrap } from "../../theme";

export type Crumb = { label: string; to?: string };

/* Cabeçalho editorial de página (§6.1/§6.3): kicker com filete dourado,
   título display, lede, meta com filete e ações. Todas as páginas do
   portal usam este shell para hierarquia consistente. */
export default function PageShell({
  kicker,
  title,
  description,
  crumbs,
  meta,
  actions,
  children,
}: {
  kicker: string;
  title: string;
  description?: ReactNode;
  crumbs?: Crumb[];
  meta?: ReactNode;
  actions?: ReactNode;
  children?: ReactNode;
}) {
  return (
    <main style={pageLight}>
      <div style={wrap}>
        <div className="aei-pagehead">
          {crumbs && crumbs.length > 0 && (
            <nav aria-label="Navegação estrutural" style={{ marginBottom: "0.7rem" }}>
              <ol style={{ display: "flex", flexWrap: "wrap", gap: "0.35rem", listStyle: "none", margin: 0, padding: 0 }}>
                {crumbs.map((c, i) => (
                  <li key={c.label} style={{ display: "flex", alignItems: "center", gap: "0.35rem" }}>
                    {i > 0 && <span aria-hidden style={{ color: L.faint, fontSize: "0.7rem" }}>›</span>}
                    {c.to ? (
                      <Link to={c.to} style={{ color: L.muted, fontSize: "0.72rem", textDecoration: "none" }}>{c.label}</Link>
                    ) : (
                      <span aria-current="page" style={{ color: L.text, fontSize: "0.72rem", fontWeight: 600 }}>{c.label}</span>
                    )}
                  </li>
                ))}
              </ol>
            </nav>
          )}
          <div className="aei-kicker">{kicker}</div>
          <h1 style={{ margin: "0.5rem 0 0.6rem" }}>{title}</h1>
          {description && <p className="aei-lede">{description}</p>}
          {(meta || actions) && (
            <div className="aei-pagehead-meta">
              <div className="flex flex-wrap align-items-center" style={{ gap: "0.7rem" }}>{meta}</div>
              <div className="flex flex-wrap align-items-center" style={{ gap: "0.5rem", marginLeft: "auto" }}>{actions}</div>
            </div>
          )}
        </div>
        {children}
      </div>
    </main>
  );
}
