import { useEffect, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { C, api } from "../theme";
import PageShell from "../components/ui/PageShell";
import { ErrorState, LoadingBlock, PartialNotice, SourceChip } from "../components/ui/States";

type Election = {
  Id: number; Year: number; Type?: string | null;
  FirstRoundDate?: string | null; SecondRoundDate?: string | null;
  OfficialSource?: string | null;
};
type ResultRow = {
  Province?: { Code: string; Name: string } | null;
  Candidate?: { FullName?: string | null } | null;
  Percentage?: number | null;
};
type Hist = { election: Election; results: ResultRow[] };
type Status = "loading" | "ok" | "error";

const TYPE_LABEL: Record<string, string> = {
  presidencial: "Presidencial",
  legislativas: "Legislativas",
  gerais: "Gerais",
};

export default function Eleicoes() {
  const { id } = useParams();
  const navigate = useNavigate();
  const [elections, setElections] = useState<Election[]>([]);
  const [hists, setHists] = useState<Record<number, Hist | null>>({});
  const [status, setStatus] = useState<Status>("loading");
  const [filter, setFilter] = useState<string>("todas");
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let alive = true;
    (async () => {
      const list = await api<Election[]>("/api/elections");
      if (!alive) return;
      if (!list) { setStatus("error"); return; }
      setElections(list);
      const entries = await Promise.all(
        list.map(async e => [e.Year, await api<Hist>(`/api/elections/${e.Year}/results`)] as const),
      );
      if (!alive) return;
      setHists(Object.fromEntries(entries));
      setStatus("ok");
      if (id) {
        const n = Number(id);
        const found = list.find(e => e.Id === n || e.Year === n);
        const has = found && entries.some(([y, h]) => y === found.Year && h && h.results.length > 0);
        if (found && has) navigate(`/resultados`, { state: { year: found.Year }, replace: true });
        else navigate("/eleicoes", { replace: true });
      }
    })();
    return () => { alive = false; };
  }, [attempt, id, navigate]);

  const types = ["todas", ...new Set(elections.map(e => e.Type ?? "outro"))];
  const visible = elections.filter(e => filter === "todas" || (e.Type ?? "outro") === filter).sort((a, b) => b.Year - a.Year);

  const coverage = (h: Hist | null) => {
    if (!h) return null;
    const provinces = new Set(h.results.filter(r => r.Province).map(r => r.Province!.Name));
    const national = h.results.filter(r => !r.Province && r.Candidate).length;
    return { national, provinces: provinces.size };
  };

  return (
    <PageShell
      kicker="Ciclos eleitorais"
      title="Eleições de 1992 a 2027"
      description="Todos os ciclos registados no portal, com tipo, datas e estado de cobertura dos resultados oficiais. Resultados provisórios e definitivos vêm exclusivamente do CNE."
      meta={<SourceChip source="CNE — Comissão Nacional Eleitoral" period="1992–2027" none={status !== "ok"} />}
      actions={
        <div className="aei-filterbar" style={{ marginBottom: 0 }}>
          <span className="aei-filterbar-label">Tipo</span>
          {types.map(t => (
            <button key={t} type="button" className="aei-chip"
              aria-pressed={filter === t}
              onClick={() => setFilter(t)}>
              {t === "todas" ? "Todas" : TYPE_LABEL[t] ?? t}
            </button>
          ))}
        </div>
      }
    >
      {status === "loading" && <LoadingBlock label="A carregar ciclos eleitorais…" lines={5} />}
      {status === "error" && (
        <ErrorState message="Não foi possível carregar a lista de eleições." onRetry={() => { setStatus("loading"); setAttempt(a => a + 1); }} />
      )}

      {status === "ok" && (
        <>
          <PartialNotice
            available={Object.values(hists).filter(h => h && h.results.length > 0).length}
            total={elections.length}
            noun="ciclos com resultados carregados"
          />
          <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fill, minmax(320px, 1fr))", gap: "0.9rem" }}>
            {visible.map(e => {
              const h = hists[e.Year] ?? null;
              const cov = coverage(h);
              const has = !!cov && cov.national > 0;
              return (
                <section key={e.Id} className="aei-panel">
                  <div style={{ display: "flex", justifyContent: "space-between", alignItems: "baseline" }}>
                    <div style={{ fontSize: "2.1rem", fontWeight: 780, fontVariantNumeric: "tabular-nums", lineHeight: 1, letterSpacing: "-0.03em" }}>
                      {e.Year}
                    </div>
                    <span style={{
                      fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.12em", textTransform: "uppercase",
                      padding: "0.24rem 0.65rem", borderRadius: 99,
                      border: `1px solid ${C.border}`, color: C.muted,
                    }}>
                      {TYPE_LABEL[e.Type ?? ""] ?? e.Type ?? "—"}
                    </span>
                  </div>

                  {e.FirstRoundDate && (
                    <div style={{ fontSize: "0.78rem", color: C.muted, marginTop: "0.45rem" }}>
                      1.ª volta {new Date(e.FirstRoundDate).toLocaleDateString("pt-AO")}
                      {e.SecondRoundDate && ` · 2.ª volta ${new Date(e.SecondRoundDate).toLocaleDateString("pt-AO")}`}
                    </div>
                  )}

                  <div style={{ fontSize: "0.82rem", color: C.muted, minHeight: "2.4rem", marginTop: "0.45rem", lineHeight: 1.55 }}>
                    {e.Year > new Date().getFullYear() ? (
                      <>Votação prevista — resultados <strong style={{ color: "var(--aei-text)" }}>sem dados carregados</strong> até à divulgação oficial.</>
                    ) : has ? (
                      <>{cov!.national} candidaturas nacionais · {cov!.provinces} províncias com detalhe</>
                    ) : (
                      <>Sem dados carregados — ingestão de resultados pendente (fonte: CNE).</>
                    )}
                  </div>

                  <div style={{ display: "flex", gap: "0.5rem", marginTop: "auto", paddingTop: "0.7rem" }}>
                    <Link to="/resultados" state={{ year: e.Year }} className="aei-btn"
                      style={{ opacity: has ? 1 : 0.55, pointerEvents: has ? "auto" : "none" }}
                      aria-disabled={!has}>
                      Ver resultados
                    </Link>
                    <Link to="/historia" className="aei-btn" style={{ color: "var(--aei-accent-text)" }}>
                      História
                    </Link>
                  </div>
                </section>
              );
            })}
          </div>
          {visible.length === 0 && (
            <p style={{ color: C.muted, fontSize: "0.85rem" }}>Sem ciclos deste tipo — escolhe outro filtro.</p>
          )}
        </>
      )}
    </PageShell>
  );
}
