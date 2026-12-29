import { slugify } from "./data";
import { api } from "./theme";

/* Índice da busca global client-side (FUNCTIONAL_SPECIFICATION §3.1: "busca global").
   Páginas estáticas + províncias + partidos/candidatos do ciclo 2022 (cache). */

export type SearchKind = "página" | "província" | "ciclo" | "partido" | "candidato";
export type SearchItem = {
  label: string;
  kind: SearchKind;
  to: string;
  state?: unknown;
  keywords?: string;
};

const PAGES: SearchItem[] = [
  { label: "Início", kind: "página", to: "/", keywords: "home portal" },
  { label: "História eleitoral", kind: "página", to: "/historia", keywords: "historia cronologia" },
  { label: "Eleições — ciclos", kind: "página", to: "/eleicoes", keywords: "eleicoes anos calendario" },
  { label: "Resultados por ano", kind: "página", to: "/resultados", keywords: "resultados votos cne" },
  { label: "Partidos", kind: "página", to: "/partidos", keywords: "partidos siglas" },
  { label: "Candidatos", kind: "página", to: "/candidatos", keywords: "candidatos presidenciais" },
  { label: "Acontecimentos", kind: "página", to: "/acontecimentos", keywords: "acontecimentos marcos" },
  { label: "Documentos", kind: "página", to: "/documentos", keywords: "documentos relatorios" },
  { label: "Províncias e território", kind: "página", to: "/geografia", keywords: "geografia mapa provincias territorio" },
  { label: "Pesquisas eleitorais", kind: "página", to: "/pesquisas", keywords: "pesquisas sondagens enquetes" },
  { label: "Indicadores", kind: "página", to: "/indicadores", keywords: "indicadores metricas analises" },
  { label: "Previsões e cenários", kind: "página", to: "/previsoes", keywords: "previsoes cenarios incerteza modelo" },
  { label: "Fontes", kind: "página", to: "/fontes", keywords: "fontes cne ine geoboundaries" },
  { label: "Metodologia", kind: "página", to: "/metodologia", keywords: "metodologia incerteza como funciona" },
  { label: "Sobre o AEI", kind: "página", to: "/sobre", keywords: "sobre projeto transparencia" },
  { label: "AI Research Desk", kind: "página", to: "/research", keywords: "research pesquisa ia chat perguntas" },
  { label: "Ciclo 2027", kind: "página", to: "/2027", keywords: "2027 ciclo eleitoral" },
  { label: "Redes sociais · sinais", kind: "página", to: "/2027/sinais", keywords: "redes sociais sinais atencao facebook tiktok x youtube" },
  { label: "Previsões 2027", kind: "página", to: "/2027/previsoes", keywords: "previsoes 2027 cenarios" },
  { label: "Candidatos 2027", kind: "página", to: "/2027/candidatos", keywords: "candidatos 2027" },
  { label: "Partidos 2027", kind: "página", to: "/2027/partidos", keywords: "partidos 2027" },
  { label: "Resultados 2027", kind: "página", to: "/2027/resultados", keywords: "resultados 2027 votacao" },
  { label: "Propostas 2027", kind: "página", to: "/2027/propostas", keywords: "propostas 2027 programas" },
  { label: "Declarações 2027", kind: "página", to: "/2027/declaracoes", keywords: "declaracoes 2027 discursos" },
  { label: "Cronologia 2027", kind: "página", to: "/2027/cronologia", keywords: "cronologia 2027 marcos datas" },
];

const CYCLES: SearchItem[] = [
  { label: "Ciclo 1992", kind: "ciclo", to: "/resultados", state: { year: 1992 }, keywords: "1992 eleicoes multiparteidistas" },
  { label: "Ciclo 2008", kind: "ciclo", to: "/resultados", state: { year: 2008 }, keywords: "2008 eleicoes" },
  { label: "Ciclo 2012", kind: "ciclo", to: "/resultados", state: { year: 2012 }, keywords: "2012 eleicoes" },
  { label: "Ciclo 2017", kind: "ciclo", to: "/resultados", state: { year: 2017 }, keywords: "2017 eleicoes" },
  { label: "Ciclo 2022", kind: "ciclo", to: "/resultados", state: { year: 2022 }, keywords: "2022 eleicoes resultados" },
  { label: "Ciclo 2027", kind: "ciclo", to: "/2027", keywords: "2027 eleicoes proximas" },
];

const GEO_TO_API = {
  Bengo: ["Bengo"], Benguela: ["Benguela"], "Bié": ["Bié"], Cabinda: ["Cabinda"],
  "Cuando Cubango": ["Cuando", "Cubango"], "Cuanza Norte": ["Cuanza-Norte"],
  "Cuanza Sul": ["Cuanza-Sul"], Cunene: ["Cunene"], Huambo: ["Huambo"], Huíla: ["Huíla"],
  Luanda: ["Luanda", "Icolo e Bengo"], "Lunda Norte": ["Lunda-Norte"], "Lunda Sul": ["Lunda-Sul"],
  Malanje: ["Malanje"], Moxico: ["Moxico", "Moxico-Leste"], Namibe: ["Namibe"],
  "Uíge": ["Uíge"], Zaire: ["Zaire"],
} as const;
const API_TO_GEO: Record<string, string> = {};
for (const [geo, names] of Object.entries(GEO_TO_API)) for (const n of names) API_TO_GEO[n] = geo;

type YearResults = {
  results: { Province: { Name: string } | null; Candidate: {
    FullName: string; BallotName?: string | null; Party: { Acronym: string; Name: string } | null;
  } | null }[];
};

let dynamic: SearchItem[] | null = null;
let dynamicPromise: Promise<SearchItem[]> | null = null;

function loadDynamic(): Promise<SearchItem[]> {
  if (dynamic) return Promise.resolve(dynamic);
  if (dynamicPromise) return dynamicPromise;
  dynamicPromise = (async () => {
    const items: SearchItem[] = [];
    try {
      const provinces = await api<{ Name: string; Capital?: string | null }[]>("/api/provinces");
      for (const p of provinces ?? []) {
        const geo = API_TO_GEO[p.Name];
        items.push({
          label: p.Name, kind: "província", to: "/geografia",
          state: geo ? { select: geo } : undefined,
          keywords: `provincia capital ${p.Capital ?? ""}`,
        });
      }
    } catch { /* sem provínicas — índice de páginas mantém-se */ }
    try {
      const hist = await api<YearResults>("/api/elections/2022/results");
      const seenParty = new Set<string>();
      const seenCand = new Set<string>();
      for (const r of hist?.results ?? []) {
        const party = r.Candidate?.Party;
        if (party && !seenParty.has(party.Acronym)) {
          seenParty.add(party.Acronym);
          items.push({
            label: `${party.Acronym} · ${party.Name}`, kind: "partido",
            to: `/partidos/${slugify(party.Acronym)}`, keywords: `partido ${party.Name}`,
          });
        }
        const cand = r.Candidate;
        if (cand) {
          const ballot = cand.BallotName ?? cand.FullName;
          if (!seenCand.has(ballot)) {
            seenCand.add(ballot);
            items.push({
              label: ballot, kind: "candidato",
              to: `/candidatos/${slugify(ballot)}`,
              keywords: `candidato ${cand.FullName} ${party?.Name ?? ""}`,
            });
          }
        }
      }
    } catch { /* sem resultados — mantém páginas e províncias */ }
    dynamic = items;
    return items;
  })();
  return dynamicPromise;
}

const norm = (s: string) => s.toLowerCase().normalize("NFD").replace(/[̀-ͯ]/g, "");

export function suggestions(): SearchItem[] {
  return [
    PAGES.find(p => p.to === "/resultados")!,
    PAGES.find(p => p.to === "/geografia")!,
    PAGES.find(p => p.to === "/previsoes")!,
    PAGES.find(p => p.to === "/research")!,
  ];
}

/** Itens estáticos já disponíveis sem rede (para resposta imediata ao primeiro techo). */
export function staticMatches(query: string): SearchItem[] {
  const nq = norm(query.trim());
  if (!nq) return [];
  return [...PAGES, ...CYCLES].filter(i =>
    norm(i.label).includes(nq) || (i.keywords ? norm(i.keywords).includes(nq) : false),
  ).slice(0, 8);
}

/** Índice completo (páginas + ciclos + províncias + partidos/candidatos 2022). */
export async function searchAll(query: string): Promise<SearchItem[]> {
  const nq = norm(query.trim());
  if (!nq) return [];
  const dyn = await loadDynamic();
  return [...PAGES, ...CYCLES, ...dyn].filter(i =>
    norm(i.label).includes(nq) || (i.keywords ? norm(i.keywords).includes(nq) : false),
  ).slice(0, 14);
}

export { loadDynamic };
