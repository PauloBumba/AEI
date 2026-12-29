import { Skeleton } from "primereact/skeleton";
import { today, fmt, cssVar } from "../../theme";

export const Source = ({ fonte }: { fonte: string }) => (
  <div style={{ fontSize: "0.66rem", marginTop: "0.5rem", color: "var(--aei-faint)" }}>
    <i className="pi pi-database" style={{ marginRight: "0.3rem" }} aria-hidden />
    {fonte} · {today()}
  </div>
);

function Kpi({ label, value, note, fonte, icon, tone }: {
  label: string; value: React.ReactNode; note: string; fonte?: string;
  icon: string; tone: string;
}) {
  return (
    <div className="col-12 sm:col-6 xl:col-3">
      <div className="aei-stat" style={{ ["--tone" as string]: tone }}>
        <span className="aei-stat-mark" aria-hidden />
        <div className="aei-stat-label" style={{ display: "inline-flex", alignItems: "center", gap: "0.45rem" }}>
          <i className={icon} style={{ color: tone, fontSize: "0.8rem" }} aria-hidden />
          {label}
        </div>
        <div className="aei-stat-value">{value}</div>
        <div className="aei-stat-note">{note}</div>
        {fonte && (
          <div className="aei-stat-source">
            <span>{fonte} · {today()}</span>
          </div>
        )}
      </div>
    </div>
  );
}

export default function Kpis({ elections, provinces, pipeline }: {
  elections: number | null; provinces: number | null; pipeline: { publications: number } | null;
}) {
  const tone = (name: string, fb: string) => cssVar(name, fb) || fb;
  return (
    <section aria-label="Indicadores nacionais" className="grid">
      <Kpi
        label="Eleições" icon="pi pi-calendar" tone={tone("--aei-blue", "#58a6ff")}
        value={elections === null ? <Skeleton width="3.5rem" height="2.2rem" /> : elections || "—"}
        note={elections === null ? "A carregar…" : elections ? "1992–2022" : "Sem dados carregados"}
        fonte="API AEI"
      />
      <Kpi
        label="Províncias" icon="pi pi-map" tone={tone("--aei-violet", "#a78bfa")}
        value={provinces === null ? <Skeleton width="3.5rem" height="2.2rem" /> : provinces || "—"}
        note={provinces === null ? "A carregar…" : provinces ? "Lei n.º 14/24" : "Sem dados carregados"}
        fonte="API AEI"
      />
      <Kpi
        label="Fontes" icon="pi pi-database" tone={tone("--aei-green", "#3fb950")}
        value="—"
        note="Sem dados carregados"
      />
      <Kpi
        label="Conteúdos" icon="pi pi-objects-column" tone={tone("--aei-orange", "#f0883e")}
        value={pipeline === null ? <Skeleton width="4.5rem" height="2.2rem" /> : pipeline.publications ? fmt(pipeline.publications) : "—"}
        note={pipeline === null ? "A carregar…" : pipeline.publications ? "Publicações processadas" : "Sem dados carregados"}
        fonte="API AEI"
      />
    </section>
  );
}
