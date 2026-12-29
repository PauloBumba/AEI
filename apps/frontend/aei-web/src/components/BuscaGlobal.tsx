import { useEffect, useMemo, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { searchAll, staticMatches, suggestions, loadDynamic, type SearchItem } from "../search";

const KIND_ICON: Record<string, string> = {
  página: "pi pi-file",
  província: "pi pi-map-marker",
  ciclo: "pi pi-calendar",
  partido: "pi pi-flag",
  candidato: "pi pi-user",
};

export default function BuscaGlobal() {
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState("");
  const [asyncRes, setAsyncRes] = useState<{ q: string; items: SearchItem[] } | null>(null);
  const [active, setActive] = useState(0);
  const inputRef = useRef<HTMLInputElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const navigate = useNavigate();

  const openDialog = () => {
    setOpen(true);
    setQuery("");
    setActive(0);
    loadDynamic();
  };
  const closeDialog = () => {
    setOpen(false);
    triggerRef.current?.focus();
  };

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") {
        e.preventDefault();
        if (open) closeDialog();
        else openDialog();
      }
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [open]);

  useEffect(() => {
    if (!open) return;
    inputRef.current?.focus();
    document.body.style.overflow = "hidden";
    return () => { document.body.style.overflow = ""; };
  }, [open]);

  useEffect(() => {
    if (!open || !query.trim()) return;
    let alive = true;
    searchAll(query).then(items => { if (alive) setAsyncRes({ q: query, items }); });
    return () => { alive = false; };
  }, [query, open]);

  /* Derivado durante o render: estático de imediato; índice completo quando chega. */
  const results = useMemo(() => {
    if (!query.trim()) return suggestions();
    if (asyncRes && asyncRes.q === query) return asyncRes.items;
    return staticMatches(query);
  }, [query, asyncRes]);

  const go = (item: SearchItem | undefined) => {
    if (!item) return;
    setOpen(false);
    navigate(item.to, item.state ? { state: item.state } : undefined);
  };

  const onInputKey = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === "ArrowDown") {
      e.preventDefault();
      setActive(a => Math.min(a + 1, results.length - 1));
    } else if (e.key === "ArrowUp") {
      e.preventDefault();
      setActive(a => Math.max(a - 1, 0));
    } else if (e.key === "Enter") {
      e.preventDefault();
      go(results[active]);
    } else if (e.key === "Escape") {
      e.preventDefault();
      closeDialog();
    }
  };

  const hint = useMemo(() => (query.trim()
    ? "↑↓ navegar · Enter abrir · Esc fechar"
    : "Pesquisa: páginas, províncias, ciclos, partidos e candidatos · Ctrl+K"), [query]);

  return (
    <>
      <button
        type="button"
        ref={triggerRef}
        className="aei-iconbtn"
        aria-label="Pesquisar no portal (Ctrl+K)"
        title="Pesquisar — Ctrl+K"
        onClick={openDialog}
      >
        <i className="pi pi-search" aria-hidden />
      </button>

      {open && (
        <div
          style={{
            position: "fixed", inset: 0, zIndex: 60,
            background: "rgba(3, 5, 8, 0.66)", backdropFilter: "blur(4px)",
            display: "flex", justifyContent: "center", alignItems: "flex-start",
            padding: "12vh 1rem 2rem",
          }}
          onMouseDown={e => { if (e.target === e.currentTarget) closeDialog(); }}
        >
          <div
            role="dialog"
            aria-modal="true"
            aria-label="Pesquisa global"
            style={{
              width: "min(560px, 100%)", background: "var(--aei-surface)",
              border: "1px solid var(--aei-border-strong)", borderRadius: 14,
              boxShadow: "0 24px 60px rgba(0,0,0,0.5)", overflow: "hidden",
              display: "flex", flexDirection: "column", maxHeight: "70vh",
            }}
          >
            <div style={{
              display: "flex", alignItems: "center", gap: "0.6rem",
              padding: "0.85rem 1rem", borderBottom: "1px solid var(--aei-border)",
            }}>
              <i className="pi pi-search" style={{ color: "var(--aei-faint)" }} aria-hidden />
              <input
                ref={inputRef}
                type="search"
                value={query}
                onChange={e => { setQuery(e.target.value); setActive(0); }}
                onKeyDown={onInputKey}
                placeholder="Procurar páginas, províncias, anos, partidos…"
                aria-label="Termo de pesquisa"
                role="combobox"
                aria-expanded={open}
                aria-controls="busca-resultados"
                aria-activedescendant={results.length ? `busca-op-${active}` : undefined}
                autoComplete="off"
                style={{
                  flex: 1, background: "transparent", border: 0, outline: "none",
                  color: "var(--aei-text)", fontSize: "0.95rem", font: "inherit", minWidth: 0,
                }}
              />
              <button type="button" className="aei-btn" style={{ minHeight: 30, padding: "0.15rem 0.6rem", fontSize: "0.7rem" }}
                onClick={closeDialog}>Esc</button>
            </div>

            <div id="busca-resultados" role="listbox" aria-label="Resultados da pesquisa"
              style={{ overflowY: "auto", padding: "0.4rem" }}>
              {results.length === 0 ? (
                <p style={{ fontSize: "0.85rem", color: "var(--aei-muted)", padding: "0.9rem 0.7rem", margin: 0 }}>
                  Sem resultados para “{query}” — tenta uma província, um ano (ex.: 2022), uma sigla ou o nome de uma página.
                </p>
              ) : results.map((r, i) => (
                <button
                  key={`${r.kind}-${r.to}-${r.label}`}
                  id={`busca-op-${i}`}
                  type="button"
                  role="option"
                  aria-selected={i === active}
                  onMouseEnter={() => setActive(i)}
                  onClick={() => go(r)}
                  style={{
                    width: "100%", display: "flex", alignItems: "center", gap: "0.7rem",
                    background: i === active ? "var(--aei-surface-2)" : "transparent",
                    border: 0, borderRadius: 8, padding: "0.6rem 0.7rem", minHeight: 44,
                    cursor: "pointer", textAlign: "left", color: "var(--aei-text)", font: "inherit",
                  }}
                >
                  <i className={KIND_ICON[r.kind] ?? "pi pi-circle"} style={{ color: "var(--aei-accent-text)", fontSize: "0.85rem" }} aria-hidden />
                  <span style={{ flex: 1, fontSize: "0.88rem", fontWeight: 600, minWidth: 0, overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap" }}>
                    {r.label}
                  </span>
                  <span style={{
                    fontSize: "0.62rem", letterSpacing: "0.08em", textTransform: "uppercase",
                    color: "var(--aei-faint)", fontWeight: 650, flexShrink: 0,
                  }}>{r.kind}</span>
                </button>
              ))}
            </div>

            <div style={{
              padding: "0.5rem 1rem", borderTop: "1px solid var(--aei-border)",
              fontSize: "0.68rem", color: "var(--aei-faint)", letterSpacing: "0.04em",
            }}>
              {hint}
            </div>
          </div>
        </div>
      )}
    </>
  );
}
