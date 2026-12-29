import { useEffect, useState } from "react";
import { C, fmt, sent, api } from "../theme";
import PageShell from "../components/ui/PageShell";
import { EmptyState, ErrorState, LoadingBlock, SourceChip } from "../components/ui/States";

type Attention = {
  EntityReference: string; PublicationsCount: number;
  TotalEngagement: number; SentimentScore: number | null; WindowStart: string;
};
type Pipeline = { publications: number; analyses: number; entityLinks: number; recentRuns: { id: number; platform: string; status: string; startedAt: string }[] };
type Status = "loading" | "ok" | "error";

export default function Sinais() {
  const [attention, setAttention] = useState<Attention[]>([]);
  const [pipeline, setPipeline] = useState<Pipeline | null>(null);
  const [status, setStatus] = useState<Status>("loading");
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let alive = true;
    const load = async () => {
      const [a, p] = await Promise.all([
        api<Attention[]>("/api/signals/attention"),
        api<Pipeline>("/api/pipeline/status"),
      ]);
      if (!alive) return;
      if (!a && !p) { setStatus("error"); return; }
      setAttention(a ?? []);
      setPipeline(p);
      setStatus("ok");
    };
    load();
    const t = setInterval(load, 15000);
    return () => { alive = false; clearInterval(t); };
  }, [attempt]);

  const topEntity = attention.length > 0
    ? [...attention].sort((a, b) => b.TotalEngagement - a.TotalEngagement)[0]
    : null;

  return (
    <PageShell
      kicker="Ciclo 2027 · redes sociais"
      title="Redes sociais · sinais de atenção"
      description={
        <>
          Menções, engajamento e sentimento por entidade — <strong>atenção ≠ intenção de voto</strong>.
          Localização só com evidência própria.
        </>
      }
      meta={
        <SourceChip
          source="Pipeline AEI · plataformas públicas"
          period="janela móvel 7 dias"
          none={status === "error"}
        />
      }
      actions={
        <span style={{
          fontSize: "0.7rem", letterSpacing: "0.08em", textTransform: "uppercase", fontWeight: 700,
          color: status === "error" ? "var(--aei-red)" : status === "ok" ? "var(--aei-green)" : "var(--aei-faint)",
        }}>
          {status === "error" ? "API offline" : status === "ok" ? "ao vivo · 15s" : "a ligar…"}
        </span>
      }
    >
      {status === "loading" && <LoadingBlock label="A carregar sinais de atenção…" lines={5} />}
      {status === "error" && (
        <ErrorState message="A API de sinais está indisponível — o resto do portal continua acessível." onRetry={() => { setStatus("loading"); setAttempt(a => a + 1); }} />
      )}

      {status === "ok" && (
        <>
          {pipeline && (
            <section className="aei-panel" style={{ marginBottom: "1.2rem" }}>
              <header style={{ marginBottom: "0.75rem" }}>
                <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                  Pipeline · acumulado desde o início
                </div>
                <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>Volume processado</h2>
              </header>
              <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(150px, 1fr))", gap: "0.8rem" }}>
                {[["Publicações", pipeline.publications], ["Análises IA", pipeline.analyses], ["Ligações", pipeline.entityLinks]].map(([l, v]) => (
                  <div key={l as string}>
                    <div style={{ fontSize: "clamp(1.4rem, 2.4vw, 1.8rem)", fontWeight: 760, letterSpacing: "-0.02em", fontVariantNumeric: "tabular-nums" }}>
                      {fmt(v as number)}
                    </div>
                    <div style={{ fontSize: "0.64rem", letterSpacing: "0.12em", textTransform: "uppercase", color: C.faint, fontWeight: 700, marginTop: "0.15rem" }}>
                      {l as string}
                    </div>
                  </div>
                ))}
              </div>
            </section>
          )}

          {attention.length === 0 ? (
            <EmptyState
              title="Sem dados carregados"
              message="Nenhuma publicação na janela móvel de 7 dias — os totais do painel acima são acumulados e a coleta continua em curso."
            />
          ) : (
            <>
              {topEntity && (
                <p className="aei-takeaway" style={{ marginTop: 0, marginBottom: "1.1rem", maxWidth: "76ch" }}>
                  Maior engajamento na janela: {topEntity.EntityReference} — {fmt(topEntity.TotalEngagement)} interações
                  em {fmt(topEntity.PublicationsCount)} publicações. Indicador de atenção, não intenção de voto.
                </p>
              )}
              <section className="aei-panel">
                <header style={{ marginBottom: "0.85rem" }}>
                  <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                    Atenção · últimos 7 dias
                  </div>
                  <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>
                    Agregado por entidade · {attention.length} entidades
                  </h2>
                </header>
                <div className="aei-table-scroll" tabIndex={0} role="region" aria-label="Tabela de sinais por entidade">
                  <table className="aei-table">
                    <caption className="aei-vh">Sinais de atenção por entidade nos últimos 7 dias</caption>
                    <thead>
                      <tr>
                        <th scope="col">Entidade</th>
                        <th scope="col" className="num">Publicações</th>
                        <th scope="col" className="num">Engagement</th>
                        <th scope="col" className="num">Sentimento</th>
                        <th scope="col">Janela</th>
                      </tr>
                    </thead>
                    <tbody>{attention.map((a, i) => (
                      <tr key={i}>
                        <td style={{ fontWeight: i === 0 ? 700 : 600 }}>{a.EntityReference}</td>
                        <td className="num">{fmt(a.PublicationsCount)}</td>
                        <td className="num">{fmt(a.TotalEngagement)}</td>
                        <td className="num" style={{ color: (a.SentimentScore ?? 0) >= 0 ? C.green : C.red, fontWeight: 600 }}>{sent(a.SentimentScore)}</td>
                        <td style={{ color: C.faint, fontSize: "0.78rem" }}>{new Date(a.WindowStart).toLocaleString("pt-AO", { day: "2-digit", month: "2-digit", hour: "2-digit" })}</td>
                      </tr>))}
                    </tbody>
                  </table>
                </div>
                <p style={{ fontSize: "0.72rem", color: C.faint, marginTop: "0.6rem" }}>
                  Indicador de atenção — não é intenção de voto. Métricas de redes sociais não representam
                  automaticamente a população angolana.
                </p>
              </section>
            </>
          )}

          {pipeline?.recentRuns.length ? (
            <section className="aei-panel" style={{ marginTop: "0.9rem" }}>
              <header style={{ marginBottom: "0.85rem" }}>
                <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
                  Coleta
                </div>
                <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>
                  Runs recentes · {pipeline.recentRuns.length}
                </h2>
              </header>
              <div className="aei-table-scroll" tabIndex={0} role="region" aria-label="Tabela de runs de coleta">
                <table className="aei-table">
                  <caption className="aei-vh">Últimas execuções do pipeline de coleta</caption>
                  <thead>
                    <tr>
                      <th scope="col" className="rank">Run</th>
                      <th scope="col">Plataforma</th>
                      <th scope="col">Estado</th>
                      <th scope="col">Início</th>
                    </tr>
                  </thead>
                  <tbody>{pipeline.recentRuns.map(r => (
                    <tr key={r.id}>
                      <td className="rank">#{r.id}</td>
                      <td style={{ fontWeight: 600 }}>{r.platform}</td>
                      <td style={{ color: r.status === "completed" ? C.green : "var(--aei-accent-text)", fontWeight: 600 }}>{r.status}</td>
                      <td style={{ color: C.muted }}>{new Date(r.startedAt).toLocaleString("pt-AO")}</td>
                    </tr>))}
                  </tbody>
                </table>
              </div>
            </section>
          ) : null}
        </>
      )}
    </PageShell>
  );
}
