import { Link, useParams } from "react-router-dom";
import { C } from "../theme";
import PageShell from "../components/ui/PageShell";
import { EmptyState, ErrorState, LoadingBlock, SourceChip } from "../components/ui/States";
import { useCatalog } from "../useCatalog";

type Indicator = {
  id: string; name: string; note: string;
  status: "ok" | "partial" | "planned"; statusLabel: string;
  route: string | null; source: string; period: string;
};
type CatalogEntry = {
  id: string; title: string; note?: string;
  date?: string | null; source?: string; statusLabel?: string;
};

/* Páginas de roadmap com estado honesto (§6.1: empty ≠ 0, nunca "0" implícito).
   Cada página declara o que vai estar, o que já está disponível e a ausência de dados. */

function Planned({ items }: { items: string[] }) {
  return (
    <section className="aei-panel">
      <header style={{ marginBottom: "0.7rem" }}>
        <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
          Em preparação
        </div>
        <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>O que vai estar aqui</h2>
      </header>
      <ul style={{ margin: 0, paddingLeft: "1.1rem", color: "var(--aei-muted)", fontSize: "0.85rem", lineHeight: 1.9 }}>
        {items.map(i => <li key={i}>{i}</li>)}
      </ul>
    </section>
  );
}

function AvailableNow({ links }: { links: { to: string; label: string; note: string }[] }) {
  return (
    <section className="aei-panel">
      <header style={{ marginBottom: "0.7rem" }}>
        <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
          Já disponível
        </div>
        <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>Explorar agora</h2>
      </header>
      <div style={{ display: "grid", gap: "0.55rem" }}>
        {links.map(l => (
          <Link key={l.to} to={l.to} className="aei-card" style={{ padding: "0.75rem 0.95rem" }}>
            <div className="aei-card-title" style={{ fontSize: "0.9rem" }}>{l.label}</div>
            <div className="aei-card-sub">{l.note}</div>
          </Link>
        ))}
      </div>
    </section>
  );
}

function Shell(props: {
  kicker: string; title: string; description: string;
  children: React.ReactNode;
}) {
  return (
    <PageShell
      kicker={props.kicker}
      title={props.title}
      description={props.description}
      meta={<SourceChip source="Roadmap AEI" none />}
    >
      {props.children}
    </PageShell>
  );
}

const grid = { display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(300px, 1fr))", gap: "0.9rem" };

export function Documentos() {
  const { data, failed, retry } = useCatalog<CatalogEntry>("/api/catalog/documents");
  const items = data?.items ?? [];

  return (
    <Shell kicker="Relatórios e documentos" title="Documentos do observatório"
      description="Relatórios, manifestos, comunicados e material eleitoral indexados — cada documento com origem, data de publicação e estado de verificação.">
      <div style={grid}>
        <Planned items={[
          "Relatórios de análise do ciclo 2027",
          "Manifestos e programas eleitorais por partido",
          "Comunicados oficiais do CNE",
          "Notas metodológicas e de cobertura",
        ]} />
        <AvailableNow links={[
          { to: "/metodologia", label: "Metodologia", note: "Como os dados são medidos e apresentados" },
          { to: "/fontes", label: "Fontes", note: "Catálogo de origens do portal" },
          { to: "/research", label: "Research Desk", note: "Pergunta ao observatório, com fonte citada" },
        ]} />
      </div>
      <div style={{ marginTop: "0.9rem" }}>
        {!data && !failed && <LoadingBlock label="A carregar catálogo de documentos…" lines={3} />}
        {failed && <ErrorState message="Não foi possível carregar o catálogo de documentos." onRetry={retry} />}
        {data && items.length === 0 && (
          <EmptyState title="Sem dados carregados"
            message="O catálogo de documentos está a ser alimentado — cada entrada entrará com origem, data e estado de verificação." />
        )}
        {data && items.length > 0 && (
          <ul style={{ listStyle: "none", margin: 0, padding: 0, display: "grid", gap: "0.65rem" }}>
            {items.map(d => (
              <li key={d.id} style={{
                padding: "0.7rem 0.9rem", borderRadius: 10, background: "var(--aei-surface-2)",
                border: "1px solid var(--aei-border)",
              }}>
                <Link to={`/documentos/${d.id}`} style={{ fontSize: "0.9rem", fontWeight: 650, color: "var(--aei-text)", textDecoration: "none" }}>
                  {d.title}
                </Link>
                <div style={{ fontSize: "0.76rem", color: "var(--aei-muted)", marginTop: "0.15rem" }}>{d.note}</div>
                <div style={{ fontSize: "0.7rem", color: "var(--aei-faint)", marginTop: "0.2rem" }}>
                  {[d.date, d.source].filter(Boolean).join(" · ")}
                </div>
              </li>
            ))}
          </ul>
        )}
      </div>
    </Shell>
  );
}

export function Acontecimentos() {
  const { data, failed, retry } = useCatalog<CatalogEntry>("/api/catalog/events");
  const items = data?.items ?? [];

  return (
    <Shell kicker="Cronologia" title="Acontecimentos do ciclo"
      description="Linha do tempo de marcos eleitorais, convenções, atos oficiais e dias de votação — sempre com data e fonte.">
      <div style={grid}>
        <Planned items={[
          "Registo eleitoral e janelas de candidatura",
          "Convenções, coligações e alianças",
          "Debates e atos oficiais de campanha",
          "Dias de votação e divulgação de resultados",
        ]} />
        <AvailableNow links={[
          { to: "/historia", label: "História eleitoral 1992–2022", note: "Ciclos já concluídos, fonte CNE" },
          { to: "/2027", label: "Central 2027", note: "Datas previstas do ciclo em curso" },
        ]} />
      </div>
      <div style={{ marginTop: "0.9rem" }}>
        {!data && !failed && <LoadingBlock label="A carregar acontecimentos…" lines={3} />}
        {failed && <ErrorState message="Não foi possível carregar a cronologia." onRetry={retry} />}
        {data && items.length === 0 && (
          <EmptyState title="Sem dados carregados"
            message="Ainda não há acontecimentos ingestados — os marcos oficiais entram assim que publicados." />
        )}
        {data && items.length > 0 && (
          <ol style={{ listStyle: "none", margin: 0, padding: 0, display: "grid", gap: "0.65rem" }}>
            {items.map(e => (
              <li key={e.id} style={{
                display: "grid", gridTemplateColumns: "110px 1fr auto", gap: "0.8rem", alignItems: "baseline",
                padding: "0.7rem 0.9rem", borderRadius: 10, background: "var(--aei-surface-2)",
                border: "1px solid var(--aei-border)",
              }}>
                <strong style={{ fontSize: "0.82rem", color: "var(--aei-accent-text)" }}>{e.date ?? "—"}</strong>
                <div>
                  <Link to={`/acontecimentos/${e.id}`} style={{ fontSize: "0.9rem", fontWeight: 650, color: "var(--aei-text)", textDecoration: "none" }}>
                    {e.title}
                  </Link>
                  <div style={{ fontSize: "0.76rem", color: "var(--aei-muted)", marginTop: "0.15rem" }}>{e.note}</div>
                </div>
                <span style={{ fontSize: "0.68rem", color: "var(--aei-faint)", textTransform: "uppercase", letterSpacing: "0.06em", fontWeight: 700 }}>
                  {e.statusLabel ?? e.source ?? ""}
                </span>
              </li>
            ))}
          </ol>
        )}
      </div>
    </Shell>
  );
}

export function Indicadores() {
  const { data, failed, retry } = useCatalog<Indicator>("/api/catalog/indicators");
  const items = data?.items ?? [];
  const color = (st: string) => st === "ok" ? "var(--aei-green)" : st === "partial" ? "var(--aei-accent-text)" : "var(--aei-faint)";

  return (
    <Shell kicker="Análises" title="Catálogo de indicadores"
      description="Indicadores públicos do AEI com fonte, período e estado de cobertura. Atenção ≠ intenção de voto; estimativas exibem metodologia e incerteza.">
      <section className="aei-panel">
        <header style={{ marginBottom: "0.85rem" }}>
          <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
            Cobertura declarada
          </div>
          <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>
            {data && items.length > 0 ? `${items.length} indicadores publicados` : "Catálogo de indicadores"}
          </h2>
        </header>
        {!data && !failed && <LoadingBlock label="A carregar indicadores…" lines={5} />}
        {failed && <ErrorState message="Não foi possível carregar o catálogo de indicadores." onRetry={retry} />}
        {data && items.length === 0 && (
          <EmptyState title="Sem dados carregados" message="O catálogo de indicadores ainda não foi publicado." />
        )}
        {data && items.length > 0 && (
          <ul style={{ listStyle: "none", margin: 0, padding: 0, display: "grid", gap: "0.65rem" }}>
            {items.map(ind => (
              <li key={ind.id} style={{
                display: "flex", justifyContent: "space-between", alignItems: "center", gap: "0.8rem",
                padding: "0.7rem 0.9rem", borderRadius: 10, background: "var(--aei-surface-2)",
                border: "1px solid var(--aei-border)", flexWrap: "wrap",
              }}>
                <div style={{ minWidth: 220, flex: 1 }}>
                  <div style={{ fontSize: "0.9rem", fontWeight: 650 }}>
                    {ind.route ? <Link to={ind.route} style={{ color: "var(--aei-text)", textDecoration: "none" }}>{ind.name}</Link> : ind.name}
                  </div>
                  <div style={{ fontSize: "0.76rem", color: "var(--aei-muted)", marginTop: "0.15rem" }}>{ind.note}</div>
                  <div style={{ fontSize: "0.7rem", color: "var(--aei-faint)", marginTop: "0.2rem" }}>
                    {ind.source} · {ind.period}
                  </div>
                </div>
                <span style={{
                  fontSize: "0.7rem", fontWeight: 700, letterSpacing: "0.06em", textTransform: "uppercase",
                  color: color(ind.status), border: `1px solid ${color(ind.status)}`,
                  padding: "0.25rem 0.6rem", borderRadius: 99, whiteSpace: "nowrap",
                }}>{ind.statusLabel}</span>
              </li>
            ))}
          </ul>
        )}
        {data && (
          <p style={{ fontSize: "0.72rem", color: "var(--aei-faint)", marginTop: "0.9rem", lineHeight: 1.6 }}>
            Estado declarado em {data.updatedAt} · fonte de cada indicador identificável na
            página de origem · “parcial” significa cobertura documentada, nunca zero implícito.
          </p>
        )}
      </section>
    </Shell>
  );
}

export function Candidatos2027() {
  return (
    <Shell kicker="Ciclo 2027 · candidaturas" title="Candidatos 2027"
      description="Registo de candidaturas ao ciclo 2027 — estado, afiliação e circunscrição, conforme publicação oficial do CNE.">
      <div style={grid}>
        <Planned items={[
          "Estado de candidatura (registrado, pendente, impugnado)",
          "Afiliação partidária e coligações",
          "Circunscrição e material de candidatura",
        ]} />
        <AvailableNow links={[
          { to: "/candidatos", label: "Candidatos 2022 (base)", note: "Lista nacional oficial CNE" },
          { to: "/eleicoes", label: "Ciclos eleitorais", note: "Estado de cada eleição no portal" },
        ]} />
      </div>
      <div style={{ marginTop: "0.9rem" }}>
        <EmptyState title="Sem dados carregados"
          message="Nenhuma candidatura de 2027 registada ainda — o registo eleitoral corre até março de 2027." />
      </div>
    </Shell>
  );
}

export function Partidos2027() {
  return (
    <Shell kicker="Ciclo 2027 · partidos" title="Partidos 2027"
      description="Formações políticas e coligações do ciclo 2027 — registo, símbolos oficiais e alianças declaradas.">
      <div style={grid}>
        <Planned items={[
          "Registo de partidos e coligações para 2027",
          "Símbolos e denominações oficiais (sem logótipos inventados)",
          "Estatutos e programas quando publicados",
        ]} />
        <AvailableNow links={[
          { to: "/partidos", label: "Partidos 2022 (base)", note: "Agregação por resultado oficial CNE" },
          { to: "/documentos", label: "Documentos", note: "Programas e comunicados quando indexados" },
        ]} />
      </div>
      <div style={{ marginTop: "0.9rem" }}>
        <EmptyState title="Sem dados carregados"
          message="O registo partidário de 2027 ainda não foi publicado — entrará com fonte e data." />
      </div>
    </Shell>
  );
}

export function Resultados2027() {
  return (
    <Shell kicker="Ciclo 2027 · resultados" title="Resultados 2027"
      description="No dia da votação: resultados provisórios e definitivos publicados exclusivamente a partir do CNE — nunca estimativas apresentadas como resultados.">
      <section className="aei-panel">
        <header style={{ marginBottom: "0.85rem" }}>
          <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
            Calendário do ciclo
          </div>
          <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>Datas previstas 2027</h2>
        </header>
        <div style={{ display: "grid", gap: "0.7rem" }}>
          <div style={{ display: "flex", gap: "0.8rem", alignItems: "baseline", fontSize: "0.88rem" }}>
            <strong style={{ color: "var(--aei-accent-text)", whiteSpace: "nowrap", fontVariantNumeric: "tabular-nums" }}>até mar/2027</strong>
            <span style={{ color: "var(--aei-muted)" }}>registo eleitoral e candidaturas</span>
          </div>
          <div style={{ display: "flex", gap: "0.8rem", alignItems: "baseline", fontSize: "0.88rem" }}>
            <strong style={{ color: "var(--aei-accent-text)", whiteSpace: "nowrap", fontVariantNumeric: "tabular-nums" }}>ago/2027</strong>
            <span style={{ color: "var(--aei-muted)" }}>votação prevista na 2.ª quinzena — a confirmar por convocação oficial do CNE</span>
          </div>
        </div>
      </section>
      <div style={{ marginTop: "0.9rem" }}>
        <EmptyState title="Sem resultados — a votação ainda não se realizou"
          message="Resultados provisórios e definitivos aparecerão aqui no dia, com fonte CNE e data de divulgação. Até lá, só estimativas — em Previsões." />
      </div>
      <div style={{ marginTop: "0.9rem" }}>
        <AvailableNow links={[
          { to: "/resultados", label: "Resultados oficiais (histórico)", note: "Último ciclo com dados: 2022" },
          { to: "/previsoes", label: "Previsões com incerteza", note: "Estimativas AEI — não são resultados" },
        ]} />
      </div>
    </Shell>
  );
}

export function Propostas2027() {
  return (
    <Shell kicker="Ciclo 2027 · propostas" title="Programas e propostas"
      description="Oferta política documentada: programas eleitorais e propostas por tema, sempre ligados ao documento de origem.">
      <div style={grid}>
        <Planned items={[
          "Programas eleitorais por partido, com página de origem",
          "Propostas indexadas por tema (economia, saúde, educação, emprego)",
          "Comparação entre propostas com citação do texto original",
        ]} />
        <AvailableNow links={[
          { to: "/documentos", label: "Documentos", note: "Catálogo de origem dos programas" },
          { to: "/research", label: "Research Desk", note: "Pergunta sobre propostas com fonte citada" },
        ]} />
      </div>
      <div style={{ marginTop: "0.9rem" }}>
        <EmptyState title="Sem dados carregados"
          message="Programas ainda não ingestados — cada proposta entrará com partido, tema e citação da fonte." />
      </div>
    </Shell>
  );
}

export function Declaracoes2027() {
  return (
    <Shell kicker="Ciclo 2027 · declarações" title="Declarações"
      description="Declarações públicas de candidatos e partidos com data, contexto e fonte — registo verificável, sem interpretação própria.">
      <div style={grid}>
        <Planned items={[
          "Declarações de candidatos e dirigentes, com data e contexto",
          "Ligação ao material de origem (artigo, vídeo, comunicado)",
          "Filtros por tema, entidade e período",
        ]} />
        <AvailableNow links={[
          { to: "/2027/sinais", label: "Sinais de atenção", note: "Menções públicas agregadas por entidade" },
          { to: "/documentos", label: "Documentos", note: "Comunicados oficiais quando indexados" },
        ]} />
      </div>
      <div style={{ marginTop: "0.9rem" }}>
        <EmptyState title="Sem dados carregados"
          message="Nenhuma declaração ingestada — o registo começa com a abertura oficial da campanha." />
      </div>
    </Shell>
  );
}

export function Cronologia2027() {
  const steps = [
    { when: "até mar/2027", what: "Registo eleitoral e candidaturas", state: "previsto" },
    { when: "ago/2027", what: "Votação — 2.ª quinzena, a confirmar por convocação do CNE", state: "previsto" },
    { when: "dia da votação", what: "Resultados provisórios e definitivos (fonte CNE)", state: "por publicar" },
  ];
  return (
    <Shell kicker="Ciclo 2027 · cronologia" title="Linha do tempo do ciclo"
      description="Marcos conhecidos do ciclo eleitoral de 2027 — datas oficiais só entram aqui quando publicadas pelo CNE.">
      <section className="aei-panel">
        <header style={{ marginBottom: "1rem" }}>
          <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
            Calendário previsto
          </div>
          <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>Marcos do ciclo 2027</h2>
        </header>
        <ol className="aei-timeline">
          {steps.map(s => (
            <li key={s.what}>
              <div className="aei-timeline-year">{s.when}</div>
              <div style={{ fontSize: "0.9rem", marginTop: "0.25rem", lineHeight: 1.6 }}>{s.what}</div>
              <span style={{
                display: "inline-block", marginTop: "0.4rem",
                fontSize: "0.66rem", fontWeight: 700, textTransform: "uppercase", letterSpacing: "0.08em",
                color: "var(--aei-faint)", border: "1px solid var(--aei-border)", borderRadius: 99, padding: "0.18rem 0.55rem",
              }}>{s.state}</span>
            </li>
          ))}
        </ol>
        <p style={{ fontSize: "0.72rem", color: "var(--aei-faint)", marginTop: "1.1rem", lineHeight: 1.65 }}>
          Fonte do calendário: calendário público do ciclo AEI · datas oficiais substituem estas estimativas assim
          que o CNE convocar. Nenhuma data aqui tem valor de convocação.
        </p>
      </section>
      <div style={{ marginTop: "0.9rem" }}>
        <AvailableNow links={[
          { to: "/2027", label: "Central 2027", note: "Painel de acompanhamento do ciclo" },
          { to: "/historia", label: "História eleitoral", note: "Ciclos anteriores, fonte CNE" },
        ]} />
      </div>
    </Shell>
  );
}

export function NaoEncontrada() {
  return (
    <PageShell kicker="Erro 404" title="Página não encontrada"
      description="Este endereço não corresponde a nenhuma área do portal. As páginas do AEI seguem o mapa de navegação abaixo.">
      <div style={{ display: "flex", gap: "0.6rem", flexWrap: "wrap" }}>
        <Link to="/" className="aei-btn aei-btn-primary">Voltar ao início</Link>
        <Link to="/eleicoes" className="aei-btn">Eleições</Link>
        <Link to="/geografia" className="aei-btn">Províncias</Link>
        <Link to="/research" className="aei-btn">Pesquisa</Link>
      </div>
      <p style={{ fontSize: "0.75rem", color: C.faint, marginTop: "1.2rem" }}>
        Também podes usar a navegação principal ou o rodapé para chegar a qualquer secção.
      </p>
    </PageShell>
  );
}

export function DocumentoDetalhe() {
  const { id } = useParams();
  const { data, failed, retry } = useCatalog<CatalogEntry>("/api/catalog/documents");
  const item = data?.items.find(d => String(d.id) === id) ?? null;

  if (failed && !data) {
    return (
      <PageShell kicker="Documentos" title="Erro ao carregar" crumbs={[{ label: "Documentos", to: "/documentos" }, { label: `#${id}` }]}>
        <ErrorState message="Não foi possível carregar o catálogo de documentos." onRetry={retry} />
      </PageShell>
    );
  }
  if (data && !item) {
    return (
      <PageShell kicker="Documentos" title={`Documento #${id}`}
        description="Ficha de documento do catálogo — origem, data de publicação e estado de verificação."
        crumbs={[{ label: "Documentos", to: "/documentos" }, { label: `#${id}` }]}
        meta={<SourceChip source="Catálogo AEI" none />}>
        <EmptyState title="Sem dados carregados"
          message={`O documento ${id} ainda não foi ingestado — o catálogo está a ser alimentado com origem, data e estado de verificação.`} />
        <div style={{ marginTop: "0.9rem", display: "flex", gap: "0.6rem", flexWrap: "wrap" }}>
          <Link to="/documentos" className="aei-btn">← Documentos</Link>
          <Link to="/fontes" className="aei-btn">Ver fontes</Link>
        </div>
      </PageShell>
    );
  }
  if (!data) {
    return (
      <PageShell kicker="Documentos" title={`Documento #${id}`} crumbs={[{ label: "Documentos", to: "/documentos" }, { label: `#${id}` }]}>
        <LoadingBlock label="A carregar documento…" lines={4} />
      </PageShell>
    );
  }
  return (
    <PageShell kicker="Documentos" title={item!.title}
      description={item!.note}
      crumbs={[{ label: "Documentos", to: "/documentos" }, { label: item!.title }]}
      meta={<SourceChip source={item!.source ?? "Catálogo AEI"} period={item!.date ?? undefined} />}>
      <section className="aei-panel">
        <header style={{ marginBottom: "0.85rem" }}>
          <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
            Ficha do documento
          </div>
          <h2 style={{ fontSize: "1.02rem", fontWeight: 720, margin: "0.3rem 0 0" }}>Metadados</h2>
        </header>
        <dl style={{ margin: 0, display: "grid", gap: "0.55rem" }}>
          <div style={{ display: "flex", justifyContent: "space-between", gap: "0.6rem", fontSize: "0.85rem" }}>
            <dt style={{ color: "var(--aei-muted)" }}>Estado</dt><dd style={{ margin: 0, fontWeight: 650 }}>{item!.statusLabel ?? "—"}</dd>
          </div>
          <div style={{ display: "flex", justifyContent: "space-between", gap: "0.6rem", fontSize: "0.85rem" }}>
            <dt style={{ color: "var(--aei-muted)" }}>Data</dt><dd style={{ margin: 0, fontWeight: 650, fontVariantNumeric: "tabular-nums" }}>{item!.date ?? "—"}</dd>
          </div>
          <div style={{ display: "flex", justifyContent: "space-between", gap: "0.6rem", fontSize: "0.85rem" }}>
            <dt style={{ color: "var(--aei-muted)" }}>Origem</dt><dd style={{ margin: 0, fontWeight: 650 }}>{item!.source ?? "—"}</dd>
          </div>
        </dl>
      </section>
      <div style={{ marginTop: "0.9rem" }}>
        <Link to="/documentos" className="aei-btn">← Documentos</Link>
      </div>
    </PageShell>
  );
}

export function AcontecimentoDetalhe() {
  const { id } = useParams();
  const { data, failed, retry } = useCatalog<CatalogEntry>("/api/catalog/events");
  const item = data?.items.find(e => String(e.id) === id) ?? null;

  if (failed && !data) {
    return (
      <PageShell kicker="Cronologia" title="Erro ao carregar" crumbs={[{ label: "Acontecimentos", to: "/acontecimentos" }, { label: `#${id}` }]}>
        <ErrorState message="Não foi possível carregar a cronologia." onRetry={retry} />
      </PageShell>
    );
  }
  if (data && !item) {
    return (
      <PageShell kicker="Cronologia" title={`Acontecimento #${id}`}
        description="Registo da linha do tempo do ciclo — data, descrição e fonte."
        crumbs={[{ label: "Acontecimentos", to: "/acontecimentos" }, { label: `#${id}` }]}
        meta={<SourceChip source="Cronologia AEI" none />}>
        <EmptyState title="Sem dados carregados"
          message={`O acontecimento ${id} ainda não foi registado — entram aqui marcos com data, descrição e fonte oficial.`} />
        <div style={{ marginTop: "0.9rem", display: "flex", gap: "0.6rem", flexWrap: "wrap" }}>
          <Link to="/acontecimentos" className="aei-btn">← Acontecimentos</Link>
          <Link to="/2027/cronologia" className="aei-btn">Cronologia 2027</Link>
        </div>
      </PageShell>
    );
  }
  if (!data) {
    return (
      <PageShell kicker="Cronologia" title={`Acontecimento #${id}`} crumbs={[{ label: "Acontecimentos", to: "/acontecimentos" }, { label: `#${id}` }]}>
        <LoadingBlock label="A carregar acontecimento…" lines={4} />
      </PageShell>
    );
  }
  return (
    <PageShell kicker="Cronologia" title={item!.title}
      description={item!.note}
      crumbs={[{ label: "Acontecimentos", to: "/acontecimentos" }, { label: item!.title }]}
      meta={<SourceChip source={item!.source ?? "Cronologia AEI"} period={item!.date ?? undefined} />}>
      <section className="aei-panel">
        <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>
          Data do marco
        </div>
        <div style={{ fontSize: "1.35rem", fontWeight: 760, letterSpacing: "-0.02em", marginTop: "0.35rem", color: "var(--aei-accent-text)", fontVariantNumeric: "tabular-nums" }}>
          {item!.date ?? "—"}
        </div>
        <p style={{ fontSize: "0.88rem", color: "var(--aei-muted)", marginTop: "0.8rem", lineHeight: 1.75, marginBottom: 0 }}>
          {item!.note ?? "Sem descrição registada."}
        </p>
      </section>
      <div style={{ marginTop: "0.9rem" }}>
        <Link to="/acontecimentos" className="aei-btn">← Acontecimentos</Link>
      </div>
    </PageShell>
  );
}
