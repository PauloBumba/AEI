import { useMemo } from "react";
import { ListPageShell } from "../components/ui/ListPageShell";
import { DataTablePanel } from "../components/ui/DataTablePanel";
import { Column } from "primereact/column";
import { EmptyState, fmtInt, useApi } from "./common";

type ResultRow = {
  Id: number;
  Province: { Name: string } | null;
  Candidate: {
    BallotName: string;
    Party: { Id: number; Acronym: string; Name: string } | null;
  } | null;
  Votes: number | null;
  Percentage: number | null;
};
type ResultsResponse = { results: ResultRow[] };

type PartyAggregate = {
  id: number;
  acronym: string;
  name: string;
  votes: number;
  percentage: number;
  candidate: string;
  provinces: number;
};

/**
 * §3.3 `/admin/partidos` — agregação dos resultados nacionais de 2022
 * (fonte única: /api/elections/2022/results; sem invenção de cadastro).
 */
export function PartidosPage() {
  const { data, error, loading, retry } = useApi<ResultsResponse>(
    "/api/elections/2022/results",
  );

  const rows = useMemo<PartyAggregate[]>(() => {
    const national = (data?.results ?? []).filter((row) => row.Province == null);
    const byParty = new Map<number, PartyAggregate>();
    for (const row of national) {
      const party = row.Candidate?.Party;
      if (!party) continue;
      const current = byParty.get(party.Id) ?? {
        id: party.Id,
        acronym: party.Acronym,
        name: party.Name,
        votes: 0,
        percentage: 0,
        candidate: row.Candidate?.BallotName ?? "—",
        provinces: 0,
      };
      current.votes += row.Votes ?? 0;
      current.percentage += row.Percentage ?? 0;
      byParty.set(party.Id, current);
    }
    // cobertura provincial: contagem de linhas provinciais por partido
    for (const row of data?.results ?? []) {
      if (!row.Province || !row.Candidate?.Party) continue;
      const agg = byParty.get(row.Candidate.Party.Id);
      if (agg) agg.provinces += 1;
    }
    return [...byParty.values()].sort((a, b) => b.votes - a.votes);
  }, [data]);

  return (
    <ListPageShell
      title="Partidos"
      singular="partido"
      plural="partidos"
      total={rows.length}
      loading={loading}
      note="resultados nacionais 2022"
      error={error}
      onRetry={retry}
    >
      {rows.length === 0 && !loading && !error && (
        <EmptyState
          icon="pi pi-flag"
          title="Sem dados carregados"
          text="Ainda não há resultados nacionais de que derivar o cadastro de partidos."
        />
      )}
      {rows.length > 0 && (
        <DataTablePanel value={rows} loading={loading} size="small">
          <Column
            field="acronym"
            header="Acrónimo"
            style={{ width: 110 }}
            sortable
          />
          <Column field="name" header="Nome" />
          <Column
            field="candidate"
            header="Candidato (lista nacional)"
            style={{ width: 200 }}
          />
          <Column
            header="Votos"
            body={(row: PartyAggregate) => fmtInt(row.votes)}
            style={{ width: 120 }}
            sortable
          />
          <Column
            header="%"
            body={(row: PartyAggregate) =>
              `${row.percentage.toFixed(2).replace(".", ",")}%`
            }
            style={{ width: 90 }}
            sortable
          />
          <Column
            header="Cobertura"
            body={(row: PartyAggregate) =>
              row.provinces > 0 ? `${row.provinces} prov.` : "—"
            }
            style={{ width: 110 }}
          />
        </DataTablePanel>
      )}
    </ListPageShell>
  );
}
