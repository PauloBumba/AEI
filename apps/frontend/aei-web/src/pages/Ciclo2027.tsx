import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { C, L, cardL, micro, microL, pageLight, panelDark, wrap, fmt, api } from "../theme";

type Prediction = { run: { id: number; model?: { name: string; version: string } }; estimates: { id: number; pointEstimate: number; candidate?: { fullName: string } }[] };
type Pipeline = { publications: number; analyses: number; entityLinks: number };
type Attention = { EntityReference: string; PublicationsCount: number; TotalEngagement: number; SentimentScore: number | null };

export default function Ciclo2027() {
  const [pr, setPr] = useState<Prediction | null>(null);
  const [p, setP] = useState<Pipeline | null>(null);
  const [att, setAtt] = useState<Attention[]>([]);

  useEffect(() => {
    api<Prediction>("/api/predictions/latest").then(setPr);
    api<Pipeline>("/api/pipeline/status").then(setP);
    api<Attention[]>("/api/signals/attention").then(a => setAtt((a ?? []).slice(0, 5)));
  }, []);

  const block = (t: string, children: React.ReactNode, to?: string, dark = true) => (
    <div style={dark ? panelDark : cardL}>
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "baseline" }}>
        <div style={dark ? micro : microL}>{t}</div>
        {to && <Link to={to} style={{ ...(dark ? micro : microL), color: dark ? C.accent : L.blue, textDecoration: "none" }}>→</Link>}
      </div>
      <div style={{ marginTop: "0.7rem" }}>{children}</div>
    </div>
  );

  return (
    <main style={pageLight}><div style={wrap}>
      <div style={{ marginBottom: "1.6rem" }}>
        <div style={microL}>Central de acompanhamento</div>
        <h1 style={{ fontSize: "1.5rem", margin: "0.3rem 0" }}>Eleições Gerais 2027</h1>
        <p style={{ color: L.muted, fontSize: "0.85rem", maxWidth: 620 }}>
          Ciclo em curso: registo eleitoral até mar/2027 · votação prevista 2ª quinzena de agosto (a confirmar por convocação oficial).
        </p>
      </div>

      <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: "0.9rem" }}>
        {block("Estado do pipeline", p ? (
          <div style={{ display: "flex", gap: "1.4rem" }}>
            {[["Publicações", p.publications], ["Análises IA", p.analyses], ["Ligações", p.entityLinks]].map(([l, v]) => (
              <div key={l as string}><div style={{ fontSize: "1.3rem", fontWeight: 700 }}>{fmt(v as number)}</div><div style={{ ...micro, color: C.faint }}>{l}</div></div>
            ))}
          </div>
        ) : "…", "/2027/sinais")}

        {block("Previsão atual", pr ? (
          <div>
            {pr.estimates.slice(0, 3).map(e => (
              <div key={e.id} style={{ display: "flex", justifyContent: "space-between", fontSize: "0.85rem", padding: "0.2rem 0" }}>
                <span>{e.candidate?.fullName}</span>
                <strong style={{ color: C.accent }}>{e.pointEstimate.toFixed(1)}%</strong>
              </div>
            ))}
          </div>
        ) : "…", "/2027/previsoes")}

        {block("Atenção — top entidades", att.length ? (
          <div>
            {att.map((a, i) => (
              <div key={i} style={{ display: "flex", justifyContent: "space-between", fontSize: "0.8rem", padding: "0.22rem 0", borderBottom: `1px solid ${C.border}` }}>
                <span>{a.EntityReference}</span>
                <span style={{ color: C.muted }}>{fmt(a.PublicationsCount)} pubs · eng {fmt(a.TotalEngagement)}</span>
              </div>
            ))}
          </div>
        ) : "Sem dados ainda", "/2027/sinais")}

        {block("Em preparação", (
          <ul style={{ color: L.muted, fontSize: "0.8rem", paddingLeft: "1rem", lineHeight: 1.8, margin: 0 }}>
            <li>Candidatos e estados de candidatura</li>
            <li>Programas e propostas documentadas</li>
            <li>Resultados provisórios (dia da votação)</li>
            <li>Territórios e inteligência geográfica</li>
          </ul>
        ), undefined, false)}
      </div>
    </div></main>
  );
}
