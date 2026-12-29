import { ListPageShell } from "../components/ui/ListPageShell";
import { DataTablePanel } from "../components/ui/DataTablePanel";
import { Column } from "primereact/column";
import { StatusChip } from "../components/ui/StatusChip";
import { MetricChart } from "../components/ui/MetricChart";
import { EmptyState, fmtDateTime, useApi } from "./common";

type Estimate = {
  id: number;
  candidate: { ballotName: string; fullName: string } | null;
  provinceCode: string | null;
  pointEstimate: number;
  lowerBound: number;
  upperBound: number;
  uncertaintyNote: string | null;
};
type Predictions = {
  run: {
    id: number;
    runAt: string;
    model: { name: string; version: string; methodology: string };
    inputSnapshot: string | null;
  };
  estimates: Estimate[];
};

/**
 * §3.3 `/admin/previsoes` — última corrida com intervalos de incerteza.
 * Atenção ≠ intenção de voto (contrato de copy da plataforma).
 */
export function PrevisoesPage() {
  const { data, error, loading, retry } = useApi<Predictions>(
    "/api/predictions/latest",
  );

  const estimates = data?.estimates ?? [];
  const national = estimates.filter((estimate) => !estimate.provinceCode);
  const chart = national.slice(0, 8);

  let limitations: string | null = null;
  if (data?.run.inputSnapshot) {
    try {
      const parsed = JSON.parse(data.run.inputSnapshot) as {
        limitations?: string;
      };
      limitations = parsed.limitations ?? null;
    } catch {
      limitations = null;
    }
  }

  return (
    <ListPageShell
      title="Previsões"
      singular="estimativa"
      plural="estimativas"
      total={estimates.length}
      loading={loading}
      note={
        data
          ? `corrida #${data.run.id} · ${fmtDateTime(data.run.runAt)}`
          : undefined
      }
      error={error}
      onRetry={retry}
      actions={
        data ? (
          <StatusChip
            label={`${data.run.model.name} v${data.run.model.version}`}
            background="var(--uni-chip-blue-bg)"
            color="var(--uni-accent)"
            title={data.run.model.methodology}
          />
        ) : undefined
      }
    >
      {estimates.length === 0 && !loading && !error && (
        <EmptyState
          icon="pi pi-chart-line"
          title="Sem dados carregados"
          text="Nenhuma corrida de previsão disponível."
        />
      )}

      {chart.length > 0 && (
        <div className="uni-panel">
          <div className="uni-panel-header">
            <h2>Estimativas nacionais (ponto + intervalo)</h2>
          </div>
          <div className="uni-panel-body">
            <MetricChart
              type="bar"
              ariaLabel="Estimativas de voto por candidato com intervalo de incerteza"
              label="Estimativa %"
              labels={chart.map(
                (estimate) => estimate.candidate?.ballotName ?? "—",
              )}
              values={chart.map((estimate) => estimate.pointEstimate)}
              height={240}
            />
            <p
              style={{
                fontSize: 11,
                color: "var(--uni-text-muted)",
                marginTop: 8,
              }}
            >
              Atenção ≠ intenção de voto. Publicar/retirar estimativas exige
              metodologia e incerteza declaradas (§6.3).
            </p>
          </div>
        </div>
      )}

      {estimates.length > 0 && (
        <DataTablePanel value={estimates} loading={loading} size="small">
          <Column
            header="Candidato"
            body={(row: Estimate) => row.candidate?.ballotName ?? "—"}
            sortable
          />
          <Column
            header="Âmbito"
            style={{ width: 120 }}
            body={(row: Estimate) => row.provinceCode ?? "nacional"}
          />
          <Column
            header="Ponto %"
            style={{ width: 110 }}
            body={(row: Estimate) =>
              `${row.pointEstimate.toFixed(2).replace(".", ",")}%`
            }
            sortable
          />
          <Column
            header="Intervalo 90%"
            style={{ width: 170 }}
            body={(row: Estimate) =>
              `${row.lowerBound.toFixed(1).replace(".", ",")} – ${row.upperBound
                .toFixed(1)
                .replace(".", ",")}%`
            }
          />
          <Column
            header="Incerteza"
            body={(row: Estimate) => row.uncertaintyNote ?? "—"}
          />
        </DataTablePanel>
      )}

      {limitations && (
        <div className="uni-panel">
          <div className="uni-panel-header">
            <h2>Limitações da corrida</h2>
          </div>
          <div className="uni-panel-body">
            <p style={{ fontSize: 12, color: "var(--uni-text-secondary)" }}>
              {limitations}
            </p>
          </div>
        </div>
      )}
    </ListPageShell>
  );
}
