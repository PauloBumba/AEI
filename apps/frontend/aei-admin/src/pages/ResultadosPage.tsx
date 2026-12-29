import { useState } from "react";
import { ListPageShell } from "../components/ui/ListPageShell";
import { DataTablePanel } from "../components/ui/DataTablePanel";
import { Column } from "primereact/column";
import { StatusChip } from "../components/ui/StatusChip";
import { ErrorBanner } from "../components/ui/ErrorBanner";
import { LoadingBlock } from "../components/ui/LoadingBlock";
import { EmptyState, fmtInt, useApi } from "./common";

type Election = { Id: number; Year: number; Type: string };
type Party = { Id: number; Acronym: string; Name: string } | null;
type Candidate = { Id: number; BallotName: string; FullName: string } | null;
type ResultRow = {
  Id: number;
  Province: { Name: string } | null;
  Candidate: Candidate;
  Votes: number | null;
  Percentage: number | null;
  Round: number;
  SourceReference: string | null;
};
type ResultsResponse = {
  election: Election;
  results: ResultRow[];
};

/** §3.3 `/admin/resultados` — resultados oficiais versionados (nunca UPDATE). */
export function ResultadosPage() {
  const elections = useApi<Election[]>("/api/elections");
  const [year, setYear] = useState(2022);
  const results = useApi<ResultsResponse>(
    elections.data ? `/api/elections/${year}/results` : null,
  );

  const rows = results.data?.results ?? [];
  const national = rows.filter((row) => row.Province == null);
  const provincial = rows.length - national.length;

  return (
    <ListPageShell
      title="Resultados"
      singular="registo"
      plural="registos"
      total={rows.length}
      loading={results.loading}
      note={year ? `ciclo ${year}` : undefined}
      error={results.error ?? elections.error}
      onRetry={() => results.retry()}
      actions={
        <div style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>
          {(elections.data ?? [{ Id: 5, Year: 2022, Type: "gerais" }]).map(
            (election) => (
              <button
                key={election.Id}
                type="button"
                className={`uni-btn ${election.Year === year ? "uni-btn-primary" : "uni-btn-ghost"}`}
                onClick={() => setYear(election.Year)}
              >
                {election.Year}
              </button>
            ),
          )}
        </div>
      }
    >
      {rows.length === 0 && !results.loading && !results.error && (
        <EmptyState
          icon="pi pi-chart-bar"
          title="Sem dados carregados"
          text={`Nenhum resultado oficial carregado para o ciclo ${year}.`}
        />
      )}

      {national.length > 0 && (
        <DataTablePanel
          value={national}
          loading={results.loading}
          emptyMessage="Sem dados"
          size="small"
        >
          <Column
            header="Candidato"
            body={(row: ResultRow) => row.Candidate?.BallotName ?? "—"}
          />
          <Column
            header="Partido"
            body={(row: ResultRow) =>
              (row.Candidate as { Party?: Party } | null)?.Party?.Acronym ??
              "—"
            }
            style={{ width: 110 }}
          />
          <Column
            header="Votos"
            body={(row: ResultRow) =>
              row.Votes != null ? fmtInt(row.Votes) : "—"
            }
            style={{ width: 120 }}
            className="text-right"
          />
          <Column
            header="%"
            body={(row: ResultRow) =>
              row.Percentage != null
                ? `${row.Percentage.toFixed(2).replace(".", ",")}%`
                : "—"
            }
            style={{ width: 90 }}
          />
          <Column
            header="Fonte"
            body={(row: ResultRow) => row.SourceReference ?? "—"}
          />
        </DataTablePanel>
      )}

      {provincial > 0 && (
        <p
          style={{
            fontSize: 12,
            color: "var(--uni-text-muted)",
            marginTop: 4,
          }}
        >
          + {fmtInt(provincial)} registos provinciais (lista completa por
          província em Geografia/Resultados públicos).
        </p>
      )}

      {rows.length > 0 && (
        <div className="flex align-items-center gap-2" style={{ marginTop: 4 }}>
          <StatusChip
            label="versionado"
            background="var(--uni-chip-blue-bg)"
            color="var(--uni-accent)"
            title="Nunca UPDATE destrutivo: nova versão com supersedes (DOMAIN_MODEL.md §3)"
          />
          <span style={{ fontSize: 11, color: "var(--uni-text-muted)" }}>
            {results.loading ? "A carregar…" : `${fmtInt(rows.length)} registos`}
          </span>
        </div>
      )}

      {results.error && (
        <ErrorBanner message={results.error} onRetry={() => results.retry()} />
      )}
      {results.loading && rows.length === 0 && <LoadingBlock />}
    </ListPageShell>
  );
}
