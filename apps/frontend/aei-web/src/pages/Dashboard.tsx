import { useEffect, useState } from "react";

const API = import.meta.env.VITE_API_URL ?? "http://localhost:5000";

type Attention = {
  EntityReference: string; PublicationsCount: number;
  TotalEngagement: number; SentimentScore: number | null;
  WindowStart: string;
};
type Prediction = {
  run: { id: number; runAt: string; model?: { name: string; version: string } };
  estimates: { id: number; pointEstimate: number; lowerBound: number; upperBound: number;
               uncertaintyNote: string; candidate?: { fullName: string } }[];
  scenarios: { id: number; name: string; probability: number; assumptions: string }[];
};
type AiProvider = {
  Name: string; Kind: string; Model: string | null; Priority: number;
  Enabled: boolean; MonthlyTokenBudget: number | null; TokensUsedThisMonth: number;
  LastError: string | null; LastUsedAt: string | null;
};
type Pipeline = {
  publications: number; analyses: number; entityLinks: number;
  recentRuns: { id: number; platform: string; status: string; startedAt: string }[];
};
type ElectionResult = {
  Id: number; Percentage: number; Votes: number;
  Candidate?: { FullName: string; Party?: { Name: string } };
};

const fmt = (n: number) => n.toLocaleString("pt-AO");
const sent = (s: number | null) =>
  s == null ? "—" : `${s > 0 ? "+" : ""}${s.toFixed(2)}`;

export default function Dashboard() {
  const [attention, setAttention] = useState<Attention[]>([]);
  const [pipeline, setPipeline] = useState<Pipeline | null>(null);
  const [results, setResults] = useState<{ election: { Year: number }; results: ElectionResult[] } | null>(null);
  const [providers, setProviders] = useState<AiProvider[]>([]);
  const [prediction, setPrediction] = useState<Prediction | null>(null);
  const [err, setErr] = useState("");

  const load = async () => {
    const get = async <T,>(path: string): Promise<T | null> => {
      try { const r = await fetch(`${API}${path}`); return r.ok ? await r.json() : null; }
      catch { return null; }
    };
    const [a, p, r, ai, pr] = await Promise.all([
      get<Attention[]>("/api/signals/attention"),
      get<Pipeline>("/api/pipeline/status"),
      get<typeof results>("/api/elections/2022/results"),
      get<AiProvider[]>("/api/ai/providers"),
      get<Prediction>("/api/predictions/latest"),
    ]);
    if (!a && !p && !r) setErr("API offline — verifique localhost:5000");
    else setErr("");
    setAttention(a ?? []); setPipeline(p); setResults(r); setProviders(ai ?? []); setPrediction(pr);
  };

  useEffect(() => {
    load();
    const t = setInterval(load, 15000);   // atualiza sozinho — dados vivos
    return () => clearInterval(t);
  }, []);

  const card: React.CSSProperties = {
    background: "#14181f", border: "1px solid #262c36", borderRadius: 12,
    padding: "1rem 1.25rem", minWidth: 150,
  };
  const th: React.CSSProperties = { textAlign: "left", padding: "0.4rem 0.6rem", color: "#8b93a1", fontSize: "0.8rem" };
  const td: React.CSSProperties = { padding: "0.45rem 0.6rem", borderTop: "1px solid #1f242e", fontSize: "0.9rem" };

  return (
    <main style={{ fontFamily: "system-ui", background: "#0d1117", color: "#e6e9ee", minHeight: "100vh", padding: "2rem" }}>
      <h1 style={{ marginBottom: 4 }}>AEI — Angola Election Intelligence</h1>
      <p style={{ color: "#8b93a1", marginTop: 0 }}>Dashboard ao vivo · pipeline de sinais · ciclo 2027</p>
      {err && <p style={{ color: "#ff7b72" }}>{err}</p>}

      {/* Pipeline em tempo real */}
      <h2>Pipeline de ingestão</h2>
      <div style={{ display: "flex", gap: "1rem", flexWrap: "wrap", marginBottom: "2rem" }}>
        <div style={card}><div style={{ fontSize: "0.75rem", color: "#8b93a1" }}>Publicações</div>
          <div style={{ fontSize: "1.8rem", fontWeight: 700 }}>{pipeline ? fmt(pipeline.publications) : "…"}</div></div>
        <div style={card}><div style={{ fontSize: "0.75rem", color: "#8b93a1" }}>Análises IA</div>
          <div style={{ fontSize: "1.8rem", fontWeight: 700 }}>{pipeline ? fmt(pipeline.analyses) : "…"}</div></div>
        <div style={card}><div style={{ fontSize: "0.75rem", color: "#8b93a1" }}>Ligações entidade</div>
          <div style={{ fontSize: "1.8rem", fontWeight: 700 }}>{pipeline ? fmt(pipeline.entityLinks) : "…"}</div></div>
        <div style={card}><div style={{ fontSize: "0.75rem", color: "#8b93a1" }}>Runs recentes</div>
          <div style={{ fontSize: "1.8rem", fontWeight: 700 }}>{pipeline?.recentRuns.length ?? "…"}</div></div>
      </div>
      {pipeline?.recentRuns.length ? (
        <table style={{ borderCollapse: "collapse", marginBottom: "2rem", minWidth: 480 }}>
          <thead><tr>{["Run", "Plataforma", "Estado", "Início"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
          <tbody>{pipeline.recentRuns.map(r => (
            <tr key={r.id}>
              <td style={td}>#{r.id}</td><td style={td}>{r.platform}</td>
              <td style={td}><span style={{ color: r.status === "completed" ? "#3fb950" : "#d29922" }}>{r.status}</span></td>
              <td style={td}>{new Date(r.startedAt).toLocaleString("pt-AO")}</td>
            </tr>))}
          </tbody>
        </table>
      ) : null}

      {/* Sinais de atenção */}
      <h2>Sinais de atenção (últimos 7 dias)</h2>
      <table style={{ borderCollapse: "collapse", marginBottom: "2rem", minWidth: 560 }}>
        <thead><tr>{["Entidade", "Publicações", "Engagement", "Sentimento", "Janela"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
        <tbody>{attention.map((a, i) => (
          <tr key={i}>
            <td style={td}>{a.EntityReference}</td>
            <td style={td}>{fmt(a.PublicationsCount)}</td>
            <td style={td}>{fmt(a.TotalEngagement)}</td>
            <td style={{ ...td, color: (a.SentimentScore ?? 0) >= 0 ? "#3fb950" : "#ff7b72" }}>{sent(a.SentimentScore)}</td>
            <td style={{ ...td, color: "#8b93a1" }}>{new Date(a.WindowStart).toLocaleString("pt-AO", { day: "2-digit", month: "2-digit", hour: "2-digit" })}</td>
          </tr>))}
        </tbody>
      </table>

      {/* Providers de IA — cadeia de fallback */}
      <h2>Inteligência artificial — providers e fallback</h2>
      <table style={{ borderCollapse: "collapse", marginBottom: "2rem", minWidth: 640 }}>
        <thead><tr>{["#", "Provider", "Tipo", "Modelo", "Tokens/mês", "Estado", "Último erro"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
        <tbody>{providers.map(pr => (
          <tr key={pr.Name}>
            <td style={td}>{pr.Priority}</td>
            <td style={td}><strong>{pr.Name}</strong></td>
            <td style={td}>{pr.Kind}</td>
            <td style={td}>{pr.Model ?? "—"}</td>
            <td style={td}>{pr.MonthlyTokenBudget ? fmt(pr.MonthlyTokenBudget) : "∞"}</td>
            <td style={{ ...td, color: pr.Enabled ? "#3fb950" : "#8b93a1" }}>{pr.Enabled ? "ativo" : "desligado"}</td>
            <td style={{ ...td, color: "#ff7b72", fontSize: "0.8rem" }}>{pr.LastError ?? "—"}</td>
          </tr>))}
        </tbody>
      </table>
      <p style={{ color: "#8b93a1", fontSize: "0.85rem", marginTop: -"1rem", marginBottom: "2rem" }}>
        Ordem de tentativa = Priority (menor primeiro). Se tokens acabam ou o provider falha → cai automaticamente para o próximo.
      </p>

      {/* Previsão — última run */}
      {prediction && (
        <>
          <h2>Previsão {prediction.run.model?.name} v{prediction.run.model?.version}
            <span style={{ color: "#8b93a1", fontWeight: 400, fontSize: "0.85rem" }}>
              {" "}· run #{prediction.run.id} · {new Date(prediction.run.runAt).toLocaleString("pt-AO")}
            </span>
          </h2>
          <div style={{ display: "flex", gap: "2rem", flexWrap: "wrap", marginBottom: "1.5rem" }}>
            <table style={{ borderCollapse: "collapse", minWidth: 420 }}>
              <thead><tr>{["Candidato", "Estimativa", "Intervalo", "Confiança"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
              <tbody>{prediction.estimates.map(e => (
                <tr key={e.id}>
                  <td style={td}>{e.candidate?.fullName}</td>
                  <td style={{ ...td, fontWeight: 700 }}>{e.pointEstimate.toFixed(1)}%</td>
                  <td style={td}>[{e.lowerBound.toFixed(1)} – {e.upperBound.toFixed(1)}]</td>
                  <td style={{ ...td, color: "#d29922", fontSize: "0.78rem" }}>{e.uncertaintyNote.slice(0, 42)}…</td>
                </tr>))}
              </tbody>
            </table>
            <div style={{ minWidth: 260 }}>
              <h3 style={{ fontSize: "0.95rem", color: "#8b93a1" }}>Cenários</h3>
              {prediction.scenarios.map(s => (
                <div key={s.id} style={{ marginBottom: "0.6rem" }}>
                  <div style={{ display: "flex", justifyContent: "space-between", fontSize: "0.9rem" }}>
                    <span>{s.name}</span><strong>{(s.probability * 100).toFixed(0)}%</strong>
                  </div>
                  <div style={{ background: "#1f242e", borderRadius: 6, height: 8, marginTop: 3 }}>
                    <div style={{ background: "#58a6ff", height: 8, borderRadius: 6, width: `${s.probability * 100}%` }} />
                  </div>
                </div>))}
              <p style={{ color: "#565e6b", fontSize: "0.75rem" }}>
                Atenção social ≠ intenção de voto · sem sondagens/população — incerteza declarada
              </p>
            </div>
          </div>
        </>
      )}

      {/* Resultados oficiais 2022 */}
      {results && (
        <>
          <h2>Resultados oficiais {results.election.Year} (CNE)</h2>
          <table style={{ borderCollapse: "collapse", minWidth: 480 }}>
            <thead><tr>{["Candidato", "Partido", "Votos", "%"].map(h => <th key={h} style={th}>{h}</th>)}</tr></thead>
            <tbody>{results.results.map(r => (
              <tr key={r.Id}>
                <td style={td}>{r.Candidate?.FullName}</td>
                <td style={td}>{r.Candidate?.Party?.Name ?? "—"}</td>
                <td style={td}>{fmt(r.Votes)}</td>
                <td style={td}>{r.Percentage.toFixed(2)}%</td>
              </tr>))}
            </tbody>
          </table>
        </>
      )}

      <p style={{ color: "#565e6b", fontSize: "0.8rem", marginTop: "3rem" }}>
        Dados de demonstração/simulados · fontes e metodologia em docs/ · Admin em /admin (convite)
      </p>
    </main>
  );
}
