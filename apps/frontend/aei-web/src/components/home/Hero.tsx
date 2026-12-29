import { useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import type { Province, Election } from "../../data";

type Hit = { label: string; hint: string; go: () => void };

const PAGES: { label: string; hint: string; to: string }[] = [
  { label: "História eleitoral", hint: "página", to: "/historia" },
  { label: "Resultados", hint: "página", to: "/resultados" },
  { label: "Províncias", hint: "página", to: "/geografia" },
  { label: "Redes sociais", hint: "página", to: "/2027/sinais" },
  { label: "Análises e indicadores", hint: "página", to: "/indicadores" },
  { label: "Pesquisas e sondagens", hint: "página", to: "/pesquisas" },
  { label: "Previsões", hint: "página", to: "/previsoes" },
  { label: "Research Desk", hint: "página", to: "/research" },
  { label: "Metodologia", hint: "página", to: "/metodologia" },
  { label: "Fontes", hint: "página", to: "/fontes" },
  { label: "Sobre o AEI", hint: "página", to: "/sobre" },
];

export default function Hero({ provinces, elections }: { provinces: Province[] | null; elections: Election[] | null }) {
  const navigate = useNavigate();
  const [q, setQ] = useState("");
  const [open, setOpen] = useState(false);

  const hits = useMemo<Hit[]>(() => {
    const term = q.trim().toLowerCase();
    if (term.length < 2) return [];
    const out: Hit[] = [];
    for (const p of provinces ?? []) {
      if (p.Name.toLowerCase().includes(term) || p.Code.toLowerCase().includes(term)) {
        out.push({ label: p.Name, hint: "província", go: () => navigate("/geografia") });
      }
    }
    for (const e of [...(elections ?? [])].sort((a, b) => b.Year - a.Year)) {
      if (String(e.Year).includes(term)) {
        out.push({
          label: `Eleições de ${e.Year}`, hint: e.Type ?? "eleição",
          go: () => navigate("/resultados", { state: { year: e.Year } }),
        });
      }
    }
    for (const p of PAGES) {
      if (p.label.toLowerCase().includes(term)) out.push({ label: p.label, hint: p.hint, go: () => navigate(p.to) });
    }
    return out.slice(0, 8);
  }, [q, provinces, elections, navigate]);

  const pick = (h: Hit) => { setOpen(false); setQ(""); h.go(); };

  return (
    <section className="aei-heroband" style={{
      background: "var(--aei-hero)", borderBottom: "1px solid var(--aei-border)",
      padding: "clamp(2.4rem, 5vw, 3.8rem) 1.5rem clamp(2.6rem, 5vw, 3.6rem)",
      overflow: "hidden",
    }}>
      <div style={{ maxWidth: 1180, margin: "0 auto" }} className="flex flex-wrap align-items-center justify-content-between gap-5">
        <div style={{ flex: "1 1 480px", maxWidth: 680 }}>
          <div className="aei-kicker" style={{ fontSize: "0.68rem" }}>
            Portal público · sem login · com fonte
          </div>
          <h1 className="aei-display" style={{ margin: "0.85rem 0 0.9rem", color: "#eef1f5" }}>
            Angola sob uma nova perspectiva de dados.
          </h1>
          <p className="aei-deck" style={{ color: "#b6bcc6" }}>
            Explore a história eleitoral, acompanhe informações públicas e consulte análises sobre o ambiente
            político-eleitoral angolano.
          </p>

          <div style={{ position: "relative", marginTop: "1.6rem", maxWidth: 560 }}>
            <i className="pi pi-search" aria-hidden style={{
              position: "absolute", left: "0.95rem", top: "50%", transform: "translateY(-50%)",
              color: "var(--aei-faint)", fontSize: "0.95rem", pointerEvents: "none", zIndex: 1,
            }} />
            <input
              className="aei-search"
              style={{ paddingLeft: "2.4rem", paddingRight: "4.2rem" }}
              type="search"
              value={q}
              placeholder="Pesquisar províncias, eleições ou páginas…"
              aria-label="Pesquisar no portal"
              onChange={(e) => { setQ(e.target.value); setOpen(true); }}
              onFocus={() => setOpen(true)}
              onBlur={() => setTimeout(() => setOpen(false), 150)}
              onKeyDown={(e) => { if (e.key === "Enter" && hits[0]) pick(hits[0]); }}
            />
            <span className="aei-kbd" aria-hidden>Ctrl K</span>
            {open && hits.length > 0 && (
              <div className="aei-search-panel" role="listbox">
                {hits.map((h) => (
                  <button key={`${h.hint}-${h.label}`} type="button" className="aei-search-item"
                    onMouseDown={(e) => e.preventDefault()} onClick={() => pick(h)}>
                    <span>{h.label}</span>
                    <span style={{ color: "var(--aei-faint)", fontSize: "0.72rem", textTransform: "uppercase", letterSpacing: "0.08em" }}>{h.hint}</span>
                  </button>
                ))}
              </div>
            )}
            {open && q.trim().length >= 2 && hits.length === 0 && (
              <div className="aei-search-panel">
                <div className="aei-search-item" style={{ cursor: "default", color: "var(--aei-faint)" }}>
                  Sem correspondência — a pesquisa cobre províncias, anos eleitorais e páginas do portal.
                </div>
              </div>
            )}
          </div>

          <div className="aei-herostrip">
            <span><i className="pi pi-history" aria-hidden /> Dados históricos</span>
            <span><i className="pi pi-map" aria-hidden /> 21 províncias</span>
            <span><i className="pi pi-search" aria-hidden /> Pesquisa pública</span>
          </div>
        </div>

        <div className="aei-seal" aria-hidden>
          <span className="aei-seal-ring" />
          <span className="aei-seal-ring-2" />
          <span className="aei-seal-tick t" />
          <span className="aei-seal-tick b" />
          <span className="aei-seal-tick l" />
          <span className="aei-seal-tick r" />
          <span className="aei-seal-core">AEI</span>
          <span className="aei-seal-motto">SABER · MEDIR · PREVER</span>
        </div>
      </div>
    </section>
  );
}
