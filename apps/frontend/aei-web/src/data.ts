/* Tipos dos endpoints públicos da API AEI usados na homepage */

export type Election = { Id: number; Year: number; Type?: string | null };
export type Province = { Id: number; Code: string; Name: string; Capital?: string | null; Population?: number | null };
export type Platform = { Id: number; Code: string; Name: string; ApiStatus?: string | null };
export type Pipeline = { publications: number; analyses?: number; entityLinks?: number };

export type Attention = {
  Id: number; Scope: string; ProvinceCode?: string | null;
  EntityType: string; EntityReference: string;
  WindowStart: string; WindowEnd: string;
  PublicationsCount: number; TotalEngagement: number; SentimentScore: number | null;
};

export type ResultRow = {
  Province: { Code: string; Name: string } | null;
  Candidate: {
    BallotName?: string | null; FullName?: string | null;
    Party?: { Acronym: string; Name: string } | null;
  } | null;
  Votes: number; Percentage: number | null;
  SourceReference?: string | null;
};

export type YearResults = {
  election: Election;
  results: ResultRow[];
};

export type Estimate = {
  candidate: { ballotName?: string | null; fullName?: string | null };
  pointEstimate: number; lowerBound: number; upperBound: number;
  uncertaintyNote?: string | null;
};

export type Scenario = { name: string; assumptions?: string | null; probability: number };

export type Prediction = {
  run: { runAt: string; model: { name: string; version: string; methodology?: string | null } };
  estimates: Estimate[];
  scenarios: Scenario[];
};

/* Resultados nacionais (sem província) ordenados por percentagem */
export const nationalRows = (results: ResultRow[]) =>
  results.filter((r) => r.Province == null && r.Candidate != null)
    .sort((a, b) => (b.Percentage ?? 0) - (a.Percentage ?? 0));

/* Por província: candidato com melhor percentagem local (Votes é nulo ao nível provincial) */
export function provinceWinners(results: ResultRow[]) {
  const byProv = new Map<string, { code: string; name: string; rows: ResultRow[] }>();
  for (const r of results) {
    if (!r.Province || r.Candidate == null) continue;
    const cur = byProv.get(r.Province.Code) ?? { code: r.Province.Code, name: r.Province.Name, rows: [] };
    cur.rows.push(r);
    byProv.set(r.Province.Code, cur);
  }
  return [...byProv.values()]
    .map((p) => {
      const top = [...p.rows].sort((a, b) => (b.Percentage ?? 0) - (a.Percentage ?? 0))[0];
      return {
        code: p.code,
        name: p.name,
        candidate: top?.Candidate?.BallotName ?? top?.Candidate?.FullName ?? "—",
        party: top?.Candidate?.Party?.Acronym ?? null,
        pct: top?.Percentage ?? 0,
      };
    })
    .sort((a, b) => b.pct - a.pct);
}

/* Slug estável para rotas de detalhe (/partidos/:slug, /candidatos/:slug) */
export const slugify = (s: string) =>
  s.toLowerCase().normalize("NFD").replace(/[\u0300-\u036f]/g, "")
    .replace(/[^a-z0-9]+/g, "-").replace(/(^-|-$)/g, "");
