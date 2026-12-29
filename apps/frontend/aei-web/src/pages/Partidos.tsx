import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { C, api } from "../theme";
import { slugify } from "../data";
import PageShell from "../components/ui/PageShell";
import { EmptyState, ErrorState, LoadingBlock, PartialNotice, SourceChip } from "../components/ui/States";

type Party = { Id: number; Acronym: string; Name: string; FoundedAt?: string | null } | null;
type Row = {
  Id: number;
  Province: { Name: string } | null;
  Candidate: { Id: number; FullName: string; BallotName?: string | null; Party: Party } | null;
  Percentage: number | null;
  Votes: number | null;
};
type Hist = { election: { Year: number }; results: Row[] };
type Status = "loading" | "ok" | "error";

type PartyAgg = {
  key: string;
  acronym: string | null;
  name: string;
  founded: string | null;
  candidates: { id: number; ballot: string; pct: number }[];
  nationalPct: number;
  provinces: Set<string>;
  bestProv: { province: string; pct: number } | null;
};

export default function Partidos() {
  const [hist, setHist] = useState<Hist | null>(null);
  const [status, setStatus] = useState<Status>("loading");
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let alive = true;
    api<Hist>("/api/elections/2022/results").then(h => {
      if (!alive) return;
      setHist(h);
      setStatus(h ? "ok" : "error");
    });
    return () => { alive = false; };
  }, [attempt]);

  const parties = ((): PartyAgg[] => {
    if (!hist) return [];
    const map = new Map<string, PartyAgg>();
    const label = (r: Row) => {
      const p = r.Candidate?.Party;
      return p ? p.Acronym : "sem-partido";
    };
    for (const r of hist.results) {
      if (r.Province || !r.Candidate) continue;
      const k = label(r);
      const p = r.Candidate.Party;
      const agg = map.get(k) ?? {
        key: k, acronym: p?.Acronym ?? null,
        name: p?.Name ?? "Candidatura sem partido registado na API",
        founded: p?.FoundedAt ?? null,
        candidates: [], nationalPct: 0, provinces: new Set(), bestProv: null,
      };
      agg.candidates.push({ id: r.Candidate.Id, ballot: r.Candidate.BallotName ?? r.Candidate.FullName, pct: r.Percentage ?? 0 });
      agg.nationalPct += r.Percentage ?? 0;
      map.set(k, agg);
    }
    for (const r of hist.results) {
      if (!r.Province || !r.Candidate) continue;
      const k = label(r);
      const agg = map.get(k);
      if (!agg) continue;
      agg.provinces.add(r.Province.Name);
      const pct = r.Percentage ?? 0;
      if (!agg.bestProv || pct > agg.bestProv.pct) agg.bestProv = { province: r.Province.Name, pct };
    }
    return [...map.values()].sort((a, b) => b.nationalPct - a.nationalPct);
  })();

  const provTotal = new Set((hist?.results ?? []).filter(r => r.Province).map(r => r.Province!.Name)).size;
  const withProv = parties.filter(p => p.provinces.size > 0).length;
  const leader = parties[0];

  return (
    <PageShell
      kicker="Partidos e coligações"
      title="Forças políticas · ciclo 2022"
      description="Agregação dos resultados oficiais CNE por partido: candidatura nacional, presença provincial e melhor resultado local. Sem classificações próprias — só dado declarado."
      meta={<SourceChip source="CNE — Comissão Nacional Eleitoral" period="eleições gerais de 2022" none={status !== "ok"} />}
      actions={<Link to="/candidatos" className="aei-btn">Ver candidatos →</Link>}
    >
      {status === "loading" && <LoadingBlock label="A carregar partidos…" lines={5} />}
      {status === "error" && (
        <ErrorState message="Não foi possível carregar os resultados de 2022." onRetry={() => { setStatus("loading"); setAttempt(a => a + 1); }} />
      )}

      {status === "ok" && parties.length === 0 && (
        <EmptyState title="Sem dados carregados" message="Sem resultados de partidos ingestados para o ciclo de 2022." />
      )}

      {status === "ok" && parties.length > 0 && (
        <>
          {leader && (
            <p className="aei-takeaway" style={{ marginTop: 0, marginBottom: "1.1rem", maxWidth: "74ch" }}>
              {leader.acronym ?? leader.name} lidera a agregação nacional de 2022 com{" "}
              {leader.nationalPct.toFixed(1)}% — presença registada em {leader.provinces.size} de {provTotal} províncias.
            </p>
          )}
          <PartialNotice available={withProv} total={parties.length} noun="partidos com presença provincial detalhada" />
          <div style={{ display: "grid", gap: "0.8rem" }}>
            {parties.map((p, i) => (
              <section key={p.key} className="aei-panel"
                style={{
                  display: "grid", gridTemplateColumns: "minmax(0, 2fr) repeat(3, minmax(90px, 1fr))",
                  gap: "0.8rem", alignItems: "center",
                }}>
                <div>
                  <div style={{ display: "flex", alignItems: "baseline", gap: "0.55rem", flexWrap: "wrap" }}>
                    <Link to={`/partidos/${slugify(p.acronym ?? "sem-partido")}`}
                      style={{ fontSize: "1.05rem", fontWeight: 730, letterSpacing: "-0.01em", color: "var(--aei-text)", textDecoration: "none" }}>
                      {p.acronym ?? p.name}
                    </Link>
                    {p.acronym && <span style={{ fontSize: "0.78rem", color: C.muted }}>{p.name}</span>}
                  </div>
                  <div style={{ fontSize: "0.75rem", color: C.faint, marginTop: "0.25rem" }}>
                    {p.founded ? `Fundado em ${new Date(p.founded).getFullYear()} · ` : ""}
                    {p.candidates.map(c => c.ballot).join(", ")}
                    {i === 0 && " · liderança nacional em 2022"}
                  </div>
                </div>
                <div>
                  <div style={{ fontSize: "1.2rem", fontWeight: 750, fontVariantNumeric: "tabular-nums", letterSpacing: "-0.02em", color: i === 0 ? "var(--aei-accent-text)" : C.text }}>
                    {p.nationalPct.toFixed(1)}%
                  </div>
                  <div style={{ fontSize: "0.64rem", letterSpacing: "0.12em", textTransform: "uppercase", color: C.faint, fontWeight: 700 }}>nacional</div>
                </div>
                <div>
                  <div style={{ fontSize: "1.2rem", fontWeight: 750, fontVariantNumeric: "tabular-nums", letterSpacing: "-0.02em" }}>
                    {p.provinces.size}<span style={{ fontSize: "0.75rem", color: C.faint }}>/ {provTotal}</span>
                  </div>
                  <div style={{ fontSize: "0.64rem", letterSpacing: "0.12em", textTransform: "uppercase", color: C.faint, fontWeight: 700 }}>províncias</div>
                </div>
                <div>
                  <div style={{ fontSize: "0.9rem", fontWeight: 700, fontVariantNumeric: "tabular-nums" }}>
                    {p.bestProv ? `${p.bestProv.pct.toFixed(1)}%` : "—"}
                  </div>
                  <div style={{ fontSize: "0.64rem", letterSpacing: "0.12em", textTransform: "uppercase", color: C.faint, fontWeight: 700 }}>
                    {p.bestProv ? p.bestProv.province : "sem detalhe"}
                  </div>
                </div>
              </section>
            ))}
          </div>
          <p className="aei-source" style={{ marginTop: "0.9rem" }}>
            Percentagem nacional = soma das candidaturas do partido na lista nacional (CNE 2022). Presença provincial
            conta províncias onde o partido teve resultado registado. Coligações não são expostas pela API —
            candidaturas sem partido aparecem como “sem partido registado”.
          </p>
        </>
      )}
    </PageShell>
  );
}
