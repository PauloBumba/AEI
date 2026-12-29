import { useMemo } from "react";
import { ListPageShell } from "../components/ui/ListPageShell";
import { DataTablePanel } from "../components/ui/DataTablePanel";
import { Column } from "primereact/column";
import { EmptyState, fmtInt, useApi } from "./common";

type ResultRow = {
  Id: number;
  Province: { Name: string } | null;
  Candidate: {
    Id: number;
    FullName: string;
    BallotName: string;
    Party: { Acronym: string } | null;
  } | null;
  Votes: number | null;
  Percentage: number | null;
};
type ResultsResponse = { results: ResultRow[] };

type CandidateRow = {
  id: number;
  name: string;
  ballot: string;
  party: string;
  votes: number;
  percentage: number;
};

/** §3.3 `/admin/candidatos` — derivados dos resultados nacionais de 2022. */
export function CandidatosPage() {
  const { data, error, loading, retry } = useApi<ResultsResponse>(
    "/api/elections/2022/results",
  );

  const rows = useMemo<CandidateRow[]>(() => {
    const national = (data?.results ?? []).filter((row) => row.Province == null);
    const byCandidate = new Map<number, CandidateRow>();
    for (const row of national) {
      const candidate = row.Candidate;
      if (!candidate) continue;
      const current = byCandidate.get(candidate.Id) ?? {
        id: candidate.Id,
        name: candidate.FullName,
        ballot: candidate.BallotName,
        party: candidate.Party?.Acronym ?? "—",
        votes: 0,
        percentage: 0,
      };
      current.votes += row.Votes ?? 0;
      current.percentage += row.Percentage ?? 0;
      byCandidate.set(candidate.Id, current);
    }
    return [...byCandidate.values()].sort((a, b) => b.votes - a.votes);
  }, [data]);

  return (
    <ListPageShell
      title="Candidatos"
      singular="candidato"
      plural="candidatos"
      total={rows.length}
      loading={loading}
      note="listas nacionais 2022"
      error={error}
      onRetry={retry}
    >
      {rows.length === 0 && !loading && !error && (
        <EmptyState
          icon="pi pi-users"
          title="Sem dados carregados"
          text="Ainda não há resultados nacionais de que derivar o cadastro de candidatos."
        />
      )}
      {rows.length > 0 && (
        <DataTablePanel value={rows} loading={loading} size="small">
          <Column
            header="Nome"
            body={(row: CandidateRow) => row.name}
            sortable
          />
          <Column
            header="Nome de urna"
            body={(row: CandidateRow) => row.ballot}
            style={{ width: 180 }}
          />
          <Column
            header="Partido"
            body={(row: CandidateRow) => row.party}
            style={{ width: 110 }}
          />
          <Column
            header="Votos"
            body={(row: CandidateRow) => fmtInt(row.votes)}
            style={{ width: 120 }}
            sortable
          />
          <Column
            header="%"
            body={(row: CandidateRow) =>
              `${row.percentage.toFixed(2).replace(".", ",")}%`
            }
            style={{ width: 90 }}
            sortable
          />
        </DataTablePanel>
      )}
    </ListPageShell>
  );
}
