import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { C, card, micro, page, wrap, fmt, api } from "../theme";

type Pipeline = { publications: number; analyses: number; entityLinks: number; recentRuns: { id: number; platform: string; status: string }[] };
type Prediction = { run: { id: number; model?: { name: string; version: string } }; estimates: { id: number; pointEstimate: number; candidate?: { fullName: string } }[] };

export default function Home() {
  const [p, setP] = useState<Pipeline | null>(null);
  const [pr, setPr] = useState<Prediction | null>(null);
  useEffect(() => {
    api<Pipeline>("/api/pipeline/status").then(setP);
    api<Prediction>("/api/predictions/latest").then(setPr);
  }, []);

  const kpi = (l: string, v: string | number) => (
    <div style={{ ...card, flex: "1 1 150px" }}>
      <div style={micro}>{l}</div>
      <div style={{ fontSize: "1.6rem", fontWeight: 650, marginTop: "0.3rem" }}>{v}</div>
    </div>
  );

  return (
    <main style={page}><div style={wrap}>
      <div style={{ marginBottom: "1.6rem" }}>
        <div style={micro}>Angola Election Intelligence</div>
        <h1 style={{ fontSize: "1.6rem", margin: "0.4rem 0 0.3rem" }}>Conhecer. Medir. Prever — ciclo 2027</h1>
        <p style={{ color: C.muted, fontSize: "0.9rem", maxWidth: 640 }}>
          Plataforma de inteligência eleitoral: história documentada, resultados oficiais CNE,
          sinais de atenção pública e previsões com incerteza declarada.
        </p>
      </div>

      <div style={{ display: "flex", gap: "0.9rem", flexWrap: "wrap", marginBottom: "2rem" }}>
        {kpi("Publicações", p ? fmt(p.publications) : "…")}
        {kpi("Análises IA", p ? fmt(p.analyses) : "…")}
        {kpi("Ligações", p ? fmt(p.entityLinks) : "…")}
        {kpi("Previsão", pr ? `run #${pr.run.id}` : "…")}
      </div>

      {pr && (
        <section style={{ ...card, marginBottom: "2rem", borderColor: "rgba(232,185,62,0.25)" }}>
          <div style={{ display: "flex", justifyContent: "space-between", alignItems: "baseline" }}>
            <div style={micro}>Previsão 2027 · {pr.run.model?.name} v{pr.run.model?.version}</div>
            <Link to="/2027/previsoes" style={{ ...micro, color: C.accent, textDecoration: "none" }}>ver detalhe →</Link>
          </div>
          <div style={{ display: "flex", gap: "1.6rem", marginTop: "0.8rem", flexWrap: "wrap" }}>
            {pr.estimates.slice(0, 3).map(e => (
              <div key={e.id}>
                <div style={{ fontSize: "1.5rem", fontWeight: 700, color: C.accent }}>{e.pointEstimate.toFixed(1)}%</div>
                <div style={{ fontSize: "0.8rem", color: C.muted }}>{e.candidate?.fullName}</div>
              </div>
            ))}
          </div>
          <p style={{ color: C.faint, fontSize: "0.72rem", marginTop: "0.9rem" }}>
            Estimativa com incerteza — não é resultado oficial. Atenção social ≠ intenção de voto.
          </p>
        </section>
      )}

      <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit,minmax(220px,1fr))", gap: "0.9rem" }}>
        {[
          ["História eleitoral", "/historia", "1992–2022 · contexto, resultados e fontes"],
          ["Resultados", "/resultados", "Por eleição, partido, candidato e província"],
          ["Sinais 2027", "/2027/sinais", "Atenção pública por plataforma e região"],
          ["Pesquisas", "/pesquisas", "Sondagens com metodologia e margem de erro"],
          ["Research Desk", "/research", "Perguntas em linguagem natural com fontes"],
        ].map(([t, to, d]) => (
          <Link key={to} to={to} style={{ ...card, textDecoration: "none", color: C.text, display: "block" }}>
            <div style={{ fontWeight: 650, fontSize: "0.95rem" }}>{t}</div>
            <div style={{ color: C.muted, fontSize: "0.78rem", marginTop: "0.3rem" }}>{d}</div>
          </Link>
        ))}
      </div>
    </div></main>
  );
}
