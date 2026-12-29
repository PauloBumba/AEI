import { useEffect, useMemo, useState } from "react";
import { useLocation } from "react-router-dom";
import { C, api, fmt } from "../theme";
import PageShell from "../components/ui/PageShell";
import { ErrorState, LoadingBlock, SourceChip } from "../components/ui/States";
import MapaAngola from "../components/MapaAngola";
import { GEO_TO_API } from "../geo";
import { provinceWinners, type Province, type ResultRow, type Attention, type YearResults } from "../data";

type Status = "loading" | "ok" | "error";

export default function Geografia() {
  const location = useLocation();
  const [provinces, setProvinces] = useState<Province[]>([]);
  const [results, setResults] = useState<ResultRow[]>([]);
  const [attention, setAttention] = useState<Attention[]>([]);
  const [status, setStatus] = useState<Status>("loading");
  const [selected, setSelected] = useState<string | null>(
    (location.state as { select?: string } | null)?.select ?? null,
  );
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let alive = true;
    (async () => {
      const [p, r, a] = await Promise.all([
        api<Province[]>("/api/provinces"),
        api<YearResults>("/api/elections/2022/results"),
        api<Attention[]>("/api/signals/attention"),
      ]);
      if (!alive) return;
      if (!p) { setStatus("error"); return; }
      setProvinces(p);
      setResults(r?.results ?? []);
      setAttention(a ?? []);
      setStatus("ok");
    })();
    return () => { alive = false; };
  }, [attempt]);

  const winners = useMemo(() => {
    const map = new Map<string, { candidate: string; party: string | null; pct: number }>();
    for (const w of provinceWinners(results)) map.set(w.name, w);
    return map;
  }, [results]);

  const byName = useMemo(() => new Map(provinces.map(p => [p.Name, p])), [provinces]);
  const attentionByCode = useMemo(() => {
    const m = new Map<string, Attention>();
    for (const a of attention) if (a.ProvinceCode) m.set(a.ProvinceCode, a);
    return m;
  }, [attention]);

  const regionInfo = (geoName: string) => {
    const members = GEO_TO_API[geoName] ?? [geoName];
    const provs = members.map(m => byName.get(m)).filter(Boolean) as Province[];
    const population = provs.reduce((s, p) => s + (p.Population ?? 0), 0);
    const winner = members.map(m => winners.get(m)).find(Boolean) ?? null;
    const att = provs.map(p => attentionByCode.get(p.Code)).find(Boolean) ?? null;
    return { members, provs, population, winner, att };
  };

  const totalPop = provinces.reduce((s, p) => s + (p.Population ?? 0), 0);
  const selectedInfo = selected ? regionInfo(selected) : null;

  const kick = {
    fontSize: "0.66rem", letterSpacing: "0.12em", textTransform: "uppercase" as const,
    color: "var(--aei-muted)", fontWeight: 700,
  };

  return (
    <PageShell
      kicker="Inteligência geográfica"
      title="Províncias e território eleitoral"
      description="Mapa de navegação territorial com população INE e vencedor do ciclo 2022 por província. O mapa é navegação — não codifica intenção de voto."
      meta={
        <>
          <SourceChip source="INE · CNE · geoBoundaries (referência auxiliar)" period="divisão atual: 21 províncias" />
        </>
      }
    >
      {status === "loading" && <LoadingBlock label="A carregar províncias…" lines={6} />}
      {status === "error" && (
        <ErrorState message="Não foi possível carregar as províncias da API." onRetry={() => { setStatus("loading"); setAttempt(a => a + 1); }} />
      )}

      {status === "ok" && (
        <>
          <p className="aei-takeaway" style={{ marginTop: 0, marginBottom: "1.1rem", maxWidth: "74ch" }}>
            {provinces.length} províncias em vigor · {fmt(totalPop)} habitantes (INE) ·{" "}
            {winners.size} com resultado CNE 2022 carregado. O mapa é navegação territorial — não codifica intenção de voto.
          </p>
          <div style={{ display: "grid", gridTemplateColumns: "minmax(0, 1.5fr) minmax(280px, 1fr)", gap: "1rem", alignItems: "start" }}>
            <section className="aei-panel">
              <div style={{ display: "flex", justifyContent: "space-between", alignItems: "baseline", marginBottom: "0.6rem", gap: "0.5rem", flexWrap: "wrap" }}>
                <div>
                  <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                    Instrumento cartográfico
                  </div>
                  <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>
                    Divisão territorial de 2021 · 18 regiões base
                  </h2>
                </div>
                {selected && (
                  <button type="button" className="aei-btn" style={{ minHeight: 32, padding: "0.2rem 0.7rem" }} onClick={() => setSelected(null)}>
                    Limpar seleção
                  </button>
                )}
              </div>
              <MapaAngola selected={selected} onSelect={setSelected} />
              <p style={{ fontSize: "0.7rem", color: "var(--aei-faint)", lineHeight: 1.6, marginTop: "0.5rem" }}>
                Mapa base: geoBoundaries ADM1 (2021) — referência auxiliar, domínio público. A divisão em vigor (Lei n.º 14/24) tem
                21 províncias (Luanda inclui Icolo e Bengo; Moxico inclui Moxico-Leste; Quando Cubango dividiu-se em
                Quando e Cubango). Resultados CNE 2022 usam a divisão do período.
              </p>
            </section>

            <aside className="aei-panel" style={{ position: "sticky", top: 84, height: "auto" }} aria-live="polite">
              {!selectedInfo ? (
                <>
                  <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                    Resumo territorial
                  </div>
                  <div style={{ display: "grid", gap: "0.7rem", marginTop: "0.8rem" }}>
                    <div>
                      <div style={{ fontSize: "1.55rem", fontWeight: 750, fontVariantNumeric: "tabular-nums", letterSpacing: "-0.02em" }}>{provinces.length}</div>
                      <div style={{ fontSize: "0.66rem", letterSpacing: "0.12em", textTransform: "uppercase", color: C.faint, fontWeight: 600 }}>províncias em vigor</div>
                    </div>
                    <div>
                      <div style={{ fontSize: "1.55rem", fontWeight: 750, fontVariantNumeric: "tabular-nums", letterSpacing: "-0.02em" }}>{fmt(totalPop)}</div>
                      <div style={{ fontSize: "0.66rem", letterSpacing: "0.12em", textTransform: "uppercase", color: C.faint, fontWeight: 600 }}>habitantes (INE, soma das províncias)</div>
                    </div>
                    <div>
                      <div style={{ fontSize: "1.55rem", fontWeight: 750, fontVariantNumeric: "tabular-nums", letterSpacing: "-0.02em" }}>{winners.size}</div>
                      <div style={{ fontSize: "0.66rem", letterSpacing: "0.12em", textTransform: "uppercase", color: C.faint, fontWeight: 600 }}>províncias com resultado 2022 carregado</div>
                    </div>
                  </div>
                  <p style={{ fontSize: "0.8rem", color: "var(--aei-muted)", marginTop: "1rem", lineHeight: 1.65 }}>
                    Seleciona uma província no mapa ou na tabela para ver capital, população e vencedor do ciclo 2022.
                  </p>
                </>
              ) : (
                <>
                  <div className="aei-kicker">Província</div>
                  <h2 style={{ fontSize: "1.15rem", margin: "0.3rem 0 0.6rem" }}>
                    {selectedInfo.members.join(" + ")}
                  </h2>
                  <dl style={{ margin: 0, display: "grid", gap: "0.55rem" }}>
                    <div style={{ display: "flex", justifyContent: "space-between", gap: "0.6rem", fontSize: "0.83rem" }}>
                      <dt style={{ color: "var(--aei-muted)" }}>Capital</dt>
                      <dd style={{ margin: 0, fontWeight: 600 }}>{selectedInfo.provs.map(p => p.Capital || "—").join(" · ")}</dd>
                    </div>
                    <div style={{ display: "flex", justifyContent: "space-between", gap: "0.6rem", fontSize: "0.83rem" }}>
                      <dt style={{ color: "var(--aei-muted)" }}>População (INE)</dt>
                      <dd style={{ margin: 0, fontWeight: 600, fontVariantNumeric: "tabular-nums" }}>{fmt(selectedInfo.population)}</dd>
                    </div>
                    <div style={{ display: "flex", justifyContent: "space-between", gap: "0.6rem", fontSize: "0.83rem" }}>
                      <dt style={{ color: "var(--aei-muted)" }}>Código(s)</dt>
                      <dd style={{ margin: 0, fontWeight: 600 }}>{selectedInfo.provs.map(p => p.Code).join(", ")}</dd>
                    </div>
                  </dl>

                  <div style={{ borderTop: "1px solid var(--aei-border)", marginTop: "0.8rem", paddingTop: "0.8rem" }}>
                    <div style={kick}>Ciclo 2022 · CNE</div>
                    {selectedInfo.winner ? (
                      <div style={{ marginTop: "0.4rem" }}>
                        <div style={{ fontSize: "0.95rem", fontWeight: 650 }}>{selectedInfo.winner.candidate}</div>
                        <div style={{ fontSize: "0.82rem", color: "var(--aei-muted)" }}>
                          {selectedInfo.winner.party ?? "—"} · <strong style={{ color: "var(--aei-accent-text)" }}>{selectedInfo.winner.pct.toFixed(1)}%</strong> (melhor resultado provincial)
                        </div>
                      </div>
                    ) : (
                      <p style={{ fontSize: "0.82rem", color: "var(--aei-muted)", marginTop: "0.4rem" }}>
                        Sem dados carregados — província criada após a divisão de 2022.
                      </p>
                    )}
                  </div>

                  <div style={{ borderTop: "1px solid var(--aei-border)", marginTop: "0.8rem", paddingTop: "0.8rem" }}>
                    <div style={kick}>Atenção nas redes · 7 dias</div>
                    {selectedInfo.att ? (
                      <div style={{ fontSize: "0.82rem", color: "var(--aei-muted)", marginTop: "0.4rem" }}>
                        {fmt(selectedInfo.att.PublicationsCount)} publicações · engajamento {fmt(selectedInfo.att.TotalEngagement)}
                        <div style={{ color: "var(--aei-faint)", fontSize: "0.72rem", marginTop: "0.25rem" }}>
                          Indicador de atenção — não é intenção de voto.
                        </div>
                      </div>
                    ) : (
                      <p style={{ fontSize: "0.82rem", color: "var(--aei-muted)", marginTop: "0.4rem" }}>
                        Sem sinais carregados nesta janela.
                      </p>
                    )}
                  </div>

                  <p className="aei-source" style={{ marginTop: "0.9rem" }}>
                    INE · população · CNE · resultado 2022
                  </p>
                </>
              )}
            </aside>
          </div>

          <section className="aei-panel" style={{ marginTop: "1rem" }}>
            <header style={{ marginBottom: "0.85rem" }}>
              <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                Cobertura territorial
              </div>
              <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>
                Tabela territorial · alternativa textual ao mapa
              </h2>
            </header>
            <div className="aei-table-scroll" tabIndex={0} role="region" aria-label="Tabela de províncias">
              <table className="aei-table">
                <caption className="aei-vh">As 21 províncias com capital, população e resultado de 2022</caption>
                <thead>
                  <tr>
                    <th scope="col">Província</th>
                    <th scope="col">Capital</th>
                    <th scope="col" className="num">População (INE)</th>
                    <th scope="col">Resultado 2022</th>
                  </tr>
                </thead>
                <tbody>
                  {[...provinces].sort((a, b) => a.Name.localeCompare(b.Name, "pt")).map(p => {
                    const w = winners.get(p.Name);
                    return (
                      <tr key={p.Id}>
                        <td>
                          <button type="button" onClick={() => {
                            const geoName = Object.entries(GEO_TO_API).find(([, v]) => v.includes(p.Name))?.[0];
                            if (geoName) setSelected(geoName);
                          }}
                            style={{ background: "none", border: 0, color: "var(--aei-accent-text)", font: "inherit", fontWeight: 650, cursor: "pointer", padding: 0, minHeight: 32 }}>
                            {p.Name}
                          </button>
                        </td>
                        <td style={{ color: "var(--aei-muted)" }}>{p.Capital || "—"}</td>
                        <td className="num">{fmt(p.Population ?? 0)}</td>
                        <td>
                          {w ? <>{w.party ?? "—"} · <span className="pct">{w.pct.toFixed(1)}%</span></> : <span style={{ color: "var(--aei-faint)" }}>Sem dados carregados</span>}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
            <p style={{ fontSize: "0.72rem", color: "var(--aei-faint)", marginTop: "0.7rem" }}>
              {winners.size} de {provinces.length} províncias com resultado CNE 2022 — as restantes foram criadas
              após a divisão usada nesse ciclo (§7: respeitar a divisão da época).
            </p>
          </section>
        </>
      )}
    </PageShell>
  );
}
