import { useEffect, useState } from "react";
import { C, L, api } from "../theme";
import PageShell from "../components/ui/PageShell";
import { EmptyState, ErrorState, LoadingBlock, SourceChip } from "../components/ui/States";

type Prediction = {
  run: { id: number; runAt: string; model?: { name: string; version: string } };
  estimates: { id: number; pointEstimate: number; lowerBound: number; upperBound: number;
               uncertaintyNote: string; candidate?: { fullName: string } }[];
  scenarios: { id: number; name: string; probability: number; assumptions: string }[];
};
type AiProvider = { Name: string; Kind: string; Priority: number; Enabled: boolean; MonthlyTokenBudget: number | null };
type Status = "loading" | "ok" | "error";

export default function Previsoes() {
  const [pr, setPr] = useState<Prediction | null>(null);
  const [providers, setProviders] = useState<AiProvider[]>([]);
  const [status, setStatus] = useState<Status>("loading");
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let alive = true;
    Promise.all([
      api<Prediction>("/api/predictions/latest"),
      api<AiProvider[]>("/api/ai/providers"),
    ]).then(([p, prov]) => {
      if (!alive) return;
      setPr(p);
      setProviders(prov ?? []);
      setStatus(p ? "ok" : "error");
    });
    return () => { alive = false; };
  }, [attempt]);

  const top = pr?.estimates.length
    ? [...pr.estimates].sort((a, b) => b.pointEstimate - a.pointEstimate)[0]
    : null;

  return (
    <PageShell
      kicker="2027 · Previsões"
      title="Estimativas de cenários com incerteza"
      description="Estimativas do modelo AEI com intervalo e nota de incerteza por candidato. Não são resultados oficiais nem sondagens."
      meta={
        status === "ok" && pr ? (
          <SourceChip
            source={`AEI ${pr.run.model?.name ?? "aei-attention"} v${pr.run.model?.version ?? "?"}`}
            period={`run #${pr.run.id}`}
            updated={new Date(pr.run.runAt).toLocaleString("pt-AO")}
          />
        ) : (
          <SourceChip source="AEI — modelo aei-attention" none />
        )
      }
    >
      {status === "loading" && <LoadingBlock label="A carregar previsões…" lines={5} />}
      {status === "error" && (
        <ErrorState message="Não foi possível carregar a previsão mais recente." onRetry={() => { setStatus("loading"); setAttempt(a => a + 1); }} />
      )}

      {status === "ok" && pr && pr.estimates.length === 0 && (
        <EmptyState
          title="Sem dados carregados"
          message="A execução mais recente não produziu estimativas — nova run pendente."
        />
      )}

      {status === "ok" && pr && pr.estimates.length > 0 && (
        <>
          {top && (
            <p className="aei-takeaway" style={{ marginTop: 0, marginBottom: "1.1rem", maxWidth: "76ch" }}>
              Run #{pr.run.id} ({new Date(pr.run.runAt).toLocaleString("pt-AO")}): {top.candidate?.fullName ?? "—"} em{" "}
              {top.pointEstimate.toFixed(1)}% [ {top.lowerBound.toFixed(1)} – {top.upperBound.toFixed(1)} ] —
              estimativa do modelo AEI, não resultado oficial. Incerteza declarada por candidato.
            </p>
          )}
          <div style={{ display: "grid", gridTemplateColumns: "1.3fr 1fr", gap: "0.9rem", marginBottom: "0.9rem" }}>
            <section className="aei-panel">
              <header style={{ marginBottom: "0.85rem" }}>
                <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                  Modelo · run #{pr.run.id}
                </div>
                <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>Estimativas por candidato</h2>
              </header>
              <div className="aei-table-scroll" tabIndex={0} role="region" aria-label="Tabela de estimativas">
                <table className="aei-table">
                  <caption className="aei-vh">Estimativas por candidato com intervalo de incerteza, modelo AEI</caption>
                  <thead>
                    <tr>
                      <th scope="col">Candidato</th>
                      <th scope="col" className="num">Estimativa</th>
                      <th scope="col" className="num">Intervalo</th>
                      <th scope="col">Base</th>
                    </tr>
                  </thead>
                  <tbody>{pr.estimates.map((e, i) => {
                    const base = e.uncertaintyNote ?? "";
                    const parts = base.split(";").map(s => s.trim()).filter(Boolean);
                    const scope = parts[0] ?? "—";
                    const hasPoll = parts.some(s => /^sondagem:\s*sim/i.test(s));
                    return (
                      <tr key={e.id}>
                        <td style={{ fontWeight: i === 0 ? 700 : 500 }}>{e.candidate?.fullName}</td>
                        <td className="num pct" style={i === 0 ? { fontWeight: 750 } : undefined}>{e.pointEstimate.toFixed(1)}%</td>
                        <td className="num" style={{ color: C.muted, whiteSpace: "nowrap" }}>
                          [{e.lowerBound.toFixed(1)} – {e.upperBound.toFixed(1)}]
                        </td>
                        <td title={base} style={{ color: C.faint, fontSize: "0.76rem", whiteSpace: "nowrap" }}>
                          {scope}
                          {hasPoll && (
                            <span style={{
                              marginLeft: "0.4rem", fontWeight: 700, fontSize: "0.64rem",
                              letterSpacing: "0.06em", textTransform: "uppercase",
                              color: "var(--aei-accent-text)",
                            }}>sondagem</span>
                          )}
                        </td>
                      </tr>
                    );
                  })}
                  </tbody>
                </table>
              </div>
              <p style={{ fontSize: "0.72rem", color: C.faint, marginTop: "0.6rem" }}>
                Estimativa do AEI — ver metodologia e incerteza. Intervalo = limite inferior–superior do modelo.
                Base = âmbito de dados da estimativa (detalhe ao passar o cursor).
              </p>
            </section>
            <section className="aei-panel">
              <header style={{ marginBottom: "0.85rem" }}>
                <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                  Cenários da run
                </div>
                <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>Probabilidade declarada</h2>
              </header>
              <div>
                {pr.scenarios.map(s => (
                  <div key={s.id} style={{ marginBottom: "0.8rem" }}>
                    <div style={{ display: "flex", justifyContent: "space-between", fontSize: "0.85rem", marginBottom: 4 }}>
                      <span>{s.name}</span><strong style={{ color: "var(--aei-accent-text)", fontVariantNumeric: "tabular-nums" }}>{(s.probability * 100).toFixed(0)}%</strong>
                    </div>
                    <div role="img" aria-label={`Probabilidade ${s.name}: ${(s.probability * 100).toFixed(0)} por cento`}
                      style={{ background: C.border, borderRadius: 99, height: 5, overflow: "hidden" }}>
                      <div style={{ background: `linear-gradient(90deg, ${C.accent}, #f5d67a)`, height: 5, borderRadius: 99, width: `${s.probability * 100}%`, transition: "width 0.6s" }} />
                    </div>
                    <div style={{ color: C.faint, fontSize: "0.7rem", marginTop: 3 }}>{s.assumptions}</div>
                  </div>))}
                {pr.scenarios.length === 0 && (
                  <p style={{ color: L.muted, fontSize: "0.82rem" }}>Sem cenários carregados para esta run.</p>
                )}
              </div>
            </section>
          </div>

          <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: "0.9rem" }}>
            <section className="aei-panel">
              <header style={{ marginBottom: "0.75rem" }}>
                <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                  Transparência do modelo
                </div>
                <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>Metodologia</h2>
              </header>
              <ul style={{ color: L.muted, fontSize: "0.8rem", paddingLeft: "1.1rem", marginTop: 0, lineHeight: 1.75 }}>
                <li>Atenção = engagement × (1+sentimento), por província</li>
                <li>Ponderada por população INE (~33M, 21 províncias)</li>
                <li>Províncias sem sinal → resultado oficial 2022 (prior)</li>
                <li>Blend com sondagem mais recente (peso calibrado)</li>
                <li>Incerteza ±15pp, aperta com volume de dados</li>
              </ul>
            </section>
            <section className="aei-panel">
              <header style={{ marginBottom: "0.75rem" }}>
                <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                  Cadeia de IA (fallback)
                </div>
                <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>Fornecedores e estado</h2>
              </header>
              {providers.length > 0 ? (
                <div className="aei-table-scroll" tabIndex={0} role="region" aria-label="Tabela de fornecedores de IA">
                  <table className="aei-table">
                    <caption className="aei-vh">Fornecedores de IA e estado</caption>
                    <thead>
                      <tr>
                        <th scope="col" className="num">#</th>
                        <th scope="col">Nome</th>
                        <th scope="col">Tipo</th>
                        <th scope="col">Estado</th>
                      </tr>
                    </thead>
                    <tbody>{providers.map(p => (
                      <tr key={p.Name}>
                        <td className="num" style={{ color: C.faint }}>{p.Priority}</td>
                        <td style={{ fontWeight: 600 }}>{p.Name}</td>
                        <td style={{ color: L.muted }}>{p.Kind}</td>
                        <td>
                          <span style={{
                            fontSize: "0.7rem", fontWeight: 700, letterSpacing: "0.08em", textTransform: "uppercase",
                            padding: "0.15rem 0.55rem", borderRadius: 99,
                            background: p.Enabled ? "rgba(21,127,114,0.14)" : "var(--aei-surface-2)",
                            color: p.Enabled ? L.green : L.muted,
                          }}>{p.Enabled ? "ativo" : "off"}</span>
                        </td>
                      </tr>))}
                    </tbody>
                  </table>
                </div>
              ) : (
                <p style={{ color: L.muted, fontSize: "0.82rem" }}>Sem dados carregados — endpoint de fornecedores indisponível.</p>
              )}
            </section>
          </div>

          <p style={{ color: L.faint, fontSize: "0.75rem", marginTop: "1.2rem", lineHeight: 1.65, maxWidth: "76ch" }}>
            <strong style={{ color: L.muted }}>Disclaimer:</strong> estas são estimativas do modelo AEI com incerteza
            declarada — não são resultados oficiais nem sondagens. Atenção social mede visibilidade,
            não intenção de voto. Resultados provisórios/definitivos vêm exclusivamente do CNE.
          </p>
        </>
      )}
    </PageShell>
  );
}
