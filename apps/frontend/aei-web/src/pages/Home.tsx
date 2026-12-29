import { useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { page, wrap, api } from "../theme";
import Hero from "../components/home/Hero";
import Kpis from "../components/home/Kpis";
import { HistoryPanel, TerritoryPanel, SocialPanel, type HistPoint } from "../components/home/IntelPanels";
import { ElectionsRow, PartiesRow, InsightsRow } from "../components/home/ShowcaseRows";
import { nationalRows, provinceWinners } from "../data";
import type { Attention, Election, Pipeline, Platform, Prediction, Province, ResultRow } from "../data";

export default function Home() {
  const navigate = useNavigate();
  const [elections, setElections] = useState<Election[] | null>(null);
  const [provinces, setProvinces] = useState<Province[] | null>(null);
  const [platforms, setPlatforms] = useState<Platform[] | null>(null);
  const [pipeline, setPipeline] = useState<Pipeline | null>(null);
  const [attention, setAttention] = useState<Attention[] | null>(null);
  const [prediction, setPrediction] = useState<Prediction | null>(null);
  const [resultsByYear, setResultsByYear] = useState<Record<number, ResultRow[]> | null>(null);

  useEffect(() => {
    api<Election[]>("/api/elections").then(setElections);
    api<Province[]>("/api/provinces").then(setProvinces);
    api<Platform[]>("/api/social-platforms").then(setPlatforms);
    api<Pipeline>("/api/pipeline/status").then(setPipeline);
    api<Attention[]>("/api/signals/attention").then(setAttention);
    api<Prediction>("/api/predictions/latest").then(setPrediction);
  }, []);

  useEffect(() => {
    if (!elections) return;
    const years = elections.filter((e) => e.Year <= 2022).map((e) => e.Year);
    let alive = true;
    Promise.all(years.map((y) => api<{ results: ResultRow[] }>(`/api/elections/${y}/results`)))
      .then((all) => {
        if (!alive) return;
        const map: Record<number, ResultRow[]> = {};
        years.forEach((y, i) => { if (all[i]?.results) map[y] = all[i].results; });
        setResultsByYear(map);
      });
    return () => { alive = false; };
  }, [elections]);

  const hist = useMemo<HistPoint[] | null>(() => {
    if (!resultsByYear) return null;
    return Object.entries(resultsByYear)
      .map(([y, rows]) => {
        const nat = nationalRows(rows);
        const [a, b] = nat;
        return {
          year: Number(y),
          first: a ? { name: a.Candidate?.BallotName ?? "—", pct: a.Percentage ?? 0 } : null,
          second: b ? { name: b.Candidate?.BallotName ?? "—", pct: b.Percentage ?? 0 } : null,
        };
      })
      .sort((x, y) => x.year - y.year);
  }, [resultsByYear]);

  const winners = useMemo(() => {
    const rows = resultsByYear?.[2022];
    if (!rows) return null;
    return provinceWinners(rows);
  }, [resultsByYear]);

  const histCount = elections?.filter((e) => e.Year <= 2022).length ?? null;

  return (
    <main style={page}>
      <Hero provinces={provinces} elections={elections} />
      <div style={wrap}>
        <section className="aei-section" aria-label="Indicadores nacionais" style={{ marginTop: 0 }}>
          <div className="aei-section-head">
            <span className="aei-section-num" aria-hidden>01</span>
            <h2 className="aei-section-title">Indicadores nacionais</h2>
            <span className="aei-section-sub">Síntese do estado do observatório</span>
          </div>
          <Kpis elections={histCount} provinces={provinces?.length ?? null} pipeline={pipeline} />
        </section>

        <section className="aei-section" aria-label="Painéis analíticos">
          <div className="aei-section-head">
            <span className="aei-section-num" aria-hidden>02</span>
            <h2 className="aei-section-title">Painéis analíticos</h2>
            <span className="aei-section-sub">Histórico · território · atenção pública</span>
          </div>
          <div className="grid">
            <HistoryPanel
              hist={hist}
              years={(elections ?? []).filter((e) => e.Year <= 2022).map((e) => e.Year).sort((a, b) => a - b)}
              onYear={(y) => navigate("/resultados", { state: { year: y } })}
            />
            <TerritoryPanel provinces={provinces} winners={winners} loading={resultsByYear === null} />
            <SocialPanel attention={attention} platforms={platforms} />
          </div>
        </section>

        <section className="aei-section" aria-label="Ciclo eleitoral e forças políticas">
          <div className="aei-section-head">
            <span className="aei-section-num" aria-hidden>03</span>
            <h2 className="aei-section-title">Ciclo eleitoral e forças políticas</h2>
            <span className="aei-section-sub">Eleições · partidos · análises</span>
          </div>
          <div className="grid">
            <ElectionsRow elections={elections} resultsByYear={resultsByYear} />
            <PartiesRow results2022={resultsByYear === null ? null : (resultsByYear[2022] ?? [])} pipeline={pipeline} />
          </div>
        </section>

        <section className="aei-section" aria-label="Previsões, notícias e pesquisa">
          <div className="aei-section-head">
            <span className="aei-section-num" aria-hidden>04</span>
            <h2 className="aei-section-title">Previsões, atualidade e pesquisa</h2>
            <span className="aei-section-sub">Modelo · fontes · Research Desk</span>
          </div>
          <div className="grid">
            <InsightsRow prediction={prediction} />
          </div>
        </section>
      </div>
    </main>
  );
}
