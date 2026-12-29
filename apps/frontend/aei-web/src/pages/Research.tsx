import { useRef, useState } from "react";
import { L } from "../theme";
import PageShell from "../components/ui/PageShell";
import { ErrorState, SourceChip } from "../components/ui/States";

type Citation = { type: string; id: number; snippet: string };
type Verification = { status: string; corroboration: string; detail: string };
type Answer = {
  sessionId: number; answerId: number; answer: string;
  modelVersion: string; citations: Citation[]; verification?: Verification;
};
type Msg = { q: string; a: Answer | null; err?: string };
type WebResult = { verified: boolean; disclaimer: string; results: { Title: string; Snippet: string; Url: string }[] };

const API = import.meta.env.VITE_API_URL ?? "http://localhost:5000";
const SUGGESTIONS = [
  "Quantas províncias tem Angola?",
  "Quem ganhou as eleições de 2022?",
  "Qual é a capital da província do Cuando?",
  "Quantos habitantes tem Luanda?",
  "Quem ganhou em Cabinda em 2022?",
  "Qual é a previsão para 2027?",
  "O que é o MPLA?",
  "Quais são os resultados de 2022?",
];

const VER_STYLE: Record<string, { bg: string; fg: string; label: string }> = {
  official:    { bg: "var(--aei-accent-soft)", fg: "var(--aei-accent-text)", label: "oficial" },
  verified:    { bg: "var(--aei-accent-soft)", fg: "var(--aei-accent-text)", label: "verificado" },
  partial:     { bg: "#fef3c7", fg: "#92400e", label: "confiança parcial" },
  unverified:  { bg: "#fee2e2", fg: "#991b1b", label: "não verificado" },
};

// markdown mínimo: **negrito** → <strong>
function Rich({ text }: { text: string }) {
  const parts = text.split(/(\*\*[^*]+\*\*)/g);
  return (
    <>
      {parts.map((p, i) =>
        p.startsWith("**") && p.endsWith("**")
          ? <strong key={i}>{p.slice(2, -2)}</strong>
          : <span key={i}>{p}</span>
      )}
    </>
  );
}

export default function Research() {
  const [q, setQ] = useState("");
  const [msgs, setMsgs] = useState<Msg[]>([]);
  const [loading, setLoading] = useState(false);
  const [web, setWeb] = useState<{ q: string; r: WebResult | null; err?: string } | null>(null);
  const [webLoading, setWebLoading] = useState(false);
  const anon = useRef(localStorage.getItem("aei:anon") ?? (() => {
    const id = crypto.randomUUID().slice(0, 16);
    localStorage.setItem("aei:anon", id);
    return id;
  })());
  const session = useRef<number | null>(null);

  async function ask(question: string) {
    if (!question.trim() || loading) return;
    const qq = question.trim().slice(0, 500);
    setQ(""); setLoading(true);
    setMsgs(m => [...m, { q: qq, a: null }]);
    try {
      const r = await fetch(`${API}/api/research/ask`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          question: qq, anonymousId: anon.current,
          sessionId: session.current ?? undefined,
        }),
      });
      if (!r.ok) throw new Error(`HTTP ${r.status}`);
      const a: Answer = await r.json();
      session.current = a.sessionId || session.current;
      setMsgs(m => m.map((x, i) => i === m.length - 1 ? { ...x, a } : x));
    } catch {
      setMsgs(m => m.map((x, i) => i === m.length - 1
        ? { ...x, err: "Não foi possível obter resposta. Tenta novamente dentro de momentos." } : x));
    } finally { setLoading(false); }
  }

  // pesquisa web avulsa — NUNCA verificada pelo AEI, mostrada à parte
  async function askWeb(question: string) {
    const qq = (question || q).trim().slice(0, 300);
    if (!qq || webLoading) return;
    setQ(""); setWebLoading(true); setWeb({ q: qq, r: null });
    try {
      const r = await fetch(`${API}/api/research/web`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ question: qq }),
      });
      if (!r.ok) throw new Error(`HTTP ${r.status}`);
      setWeb({ q: qq, r: await r.json() });
    } catch {
      setWeb({ q: qq, r: null, err: "Pesquisa web indisponível. Tenta novamente." });
    } finally { setWebLoading(false); }
  }

  function newChat() {
    session.current = null;
    setMsgs([]); setQ(""); setLoading(false); setWeb(null);
  }

  return (
    <PageShell
      kicker="AI Research Desk · público · sem conta"
      title="Pergunta ao observatório"
      description="Respostas baseadas nos dados e documentos do AEI — eleições, províncias, candidatos, previsões e sinais — sempre com fonte citada. Podes aprofundar: a conversa lembra as últimas perguntas. Quando o AEI não tem a informação, o sistema diz isso em vez de inventar. A pesquisa web está disponível à parte, sempre marcada como não verificada."
      meta={<SourceChip source="Base de dados e documentos AEI" period="resposta em segundos" none={loading} />}
    >
      <div style={{ maxWidth: 780 }}>
        {msgs.length === 0 && (
          <div className="aei-filterbar" style={{ marginBottom: "1.6rem" }}>
            <span className="aei-filterbar-label">Sugestões</span>
            {SUGGESTIONS.map(s => (
              <button key={s} type="button" className="aei-chip" onClick={() => ask(s)}>
                {s}
              </button>
            ))}
          </div>
        )}

        <form onSubmit={e => { e.preventDefault(); ask(q); }} style={{ display: "flex", gap: "0.5rem", marginBottom: "0.5rem" }}>
          <label className="aei-vh" htmlFor="research-q">A tua pergunta</label>
          <input
            id="research-q"
            value={q}
            onChange={e => setQ(e.target.value)}
            placeholder={msgs.length ? "Aprofunda: ex. 'e em Benguela?' ou 'explica melhor'" : "Ex.: Quantas províncias tem Angola?"}
            maxLength={500}
            className="aei-search"
            style={{ flex: 1, minHeight: 44 }}
          />
          <button
            type="submit"
            className="aei-btn aei-btn-primary"
            disabled={loading || !q.trim()}
            style={{ opacity: loading || !q.trim() ? 0.55 : 1, minHeight: 44 }}
          >{loading ? "A pensar…" : "Perguntar"}</button>
          <button
            type="button"
            onClick={() => askWeb(q)}
            disabled={webLoading || !q.trim()}
            title="Pesquisa web externa — resultados NÃO verificados pelo AEI"
            style={{
              minHeight: 44, padding: "0 0.9rem", borderRadius: 8, cursor: "pointer",
              border: `1px solid ${L.border}`, background: "transparent", color: L.muted,
              fontSize: "0.78rem", fontWeight: 600, opacity: webLoading || !q.trim() ? 0.55 : 1,
            }}
          >{webLoading ? "…" : "Web ↗"}</button>
          {msgs.length > 0 && (
            <button type="button" onClick={newChat} className="aei-btn" style={{ minHeight: 44 }}>
              Nova conversa
            </button>
          )}
        </form>
        <div style={{ fontSize: "0.7rem", color: L.faint, marginBottom: "1.4rem" }}>{q.length}/500</div>

        {msgs.map((m, i) => (
          <div key={i} style={{ marginBottom: "1.2rem" }}>
            <div style={{
              fontSize: "0.78rem", fontWeight: 700, color: "var(--aei-accent-text)",
              marginBottom: "0.4rem", paddingLeft: "0.6rem", borderLeft: `3px solid var(--aei-accent)`,
            }}>Tu: {m.q}</div>

            {m.a === null && !m.err && (
              <div role="status" aria-live="polite" className="aei-state">
                <div className="aei-state-title">A pensar…</div>
                <p className="aei-state-msg">A consultar a base do AEI e a preparar a resposta com fontes.</p>
              </div>
            )}

            {m.err && <ErrorState message={m.err} onRetry={() => ask(m.q)} />}

            {m.a && (
              <section className="aei-panel">
                <div style={{ display: "flex", gap: "0.5rem", alignItems: "center", flexWrap: "wrap", marginBottom: "0.2rem" }}>
                  <span style={{ fontSize: "0.64rem", letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)", fontWeight: 700 }}>
                    Resposta · {m.a.modelVersion}
                  </span>
                  {m.a.verification && (() => {
                    const v = VER_STYLE[m.a.verification.status] ?? VER_STYLE.unverified;
                    return (
                      <span title={m.a.verification.detail} style={{
                        fontSize: "0.62rem", fontWeight: 700, letterSpacing: "0.06em", textTransform: "uppercase",
                        padding: "0.15rem 0.55rem", borderRadius: 99, background: v.bg, color: v.fg,
                      }}>{v.label}</span>
                    );
                  })()}
                </div>
                <p style={{ fontSize: "0.95rem", lineHeight: 1.75, color: L.text, margin: "0.7rem 0 1rem", whiteSpace: "pre-wrap" }}>
                  <Rich text={m.a.answer} />
                </p>
                {m.a.citations.length > 0 && (
                  <div style={{ borderTop: `1px solid ${L.border}`, paddingTop: "0.9rem" }}>
                    <div style={{ fontSize: "0.64rem", letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-muted)", fontWeight: 700 }}>
                      Fontes citadas ({m.a.citations.length})
                    </div>
                    <ul style={{ margin: "0.5rem 0 0", padding: 0, listStyle: "none" }}>
                      {m.a.citations.map((c, j) => (
                        <li key={j} style={{
                          fontSize: "0.8rem", color: L.muted, padding: "0.35rem 0",
                          borderBottom: j < m.a!.citations.length - 1 ? `1px solid ${L.border}` : "none",
                        }}>
                          <span style={{
                            display: "inline-block", padding: "0.1rem 0.5rem", borderRadius: 6,
                            background: "var(--aei-accent-soft)", color: "var(--aei-accent-text)", fontWeight: 600, marginRight: "0.5rem",
                          }}>{c.type} #{c.id}</span>
                          {c.snippet}
                        </li>
                      ))}
                    </ul>
                  </div>
                )}
              </section>
            )}
          </div>
        ))}

        {web && (
          <section style={{
            marginTop: "1.4rem", background: "var(--aei-surface)",
            border: `1px dashed ${L.border}`, borderRadius: 12, padding: "1rem 1.2rem",
          }}>
            <div style={{ fontSize: "0.66rem", letterSpacing: "0.12em", textTransform: "uppercase", color: "#92400e", fontWeight: 700 }}>
              Pesquisa web · NÃO verificado pelo AEI
            </div>
            <div style={{ fontSize: "0.78rem", color: L.muted, margin: "0.3rem 0 0.7rem" }}>
              “{web.q}” — {web.r?.disclaimer}
            </div>
            {web.err && <div style={{ fontSize: "0.85rem", color: "#991b1b" }}>{web.err}</div>}
            {web.r?.results.map((h, i) => (
              <div key={i} style={{ padding: "0.5rem 0", borderBottom: i < web.r!.results.length - 1 ? `1px solid ${L.border}` : "none" }}>
                <a href={h.Url} target="_blank" rel="noopener noreferrer" style={{ fontSize: "0.85rem", fontWeight: 600, color: "var(--aei-accent-text)" }}>
                  {h.Title}
                </a>
                <div style={{ fontSize: "0.78rem", color: L.muted, marginTop: "0.15rem" }}>{h.Snippet}</div>
              </div>
            ))}
            {web.r && web.r.results.length === 0 && (
              <div style={{ fontSize: "0.85rem", color: L.faint }}>Sem resultados.</div>
            )}
          </section>
        )}

        {msgs.length === 0 && !loading && (
          <div style={{
            border: `1px dashed ${L.border}`, borderRadius: 12, background: "var(--aei-surface)",
            padding: "1.1rem 1.3rem", color: L.faint, fontSize: "0.85rem", lineHeight: 1.7,
          }}>
            Podes perguntar sobre qualquer tema — o sistema tenta primeiro os dados do AEI
            (resultados CNE, províncias, previsões, sondagens) e, se não encontrar,
            pesquisa na internet com a fonte sempre identificada. Depois podes
            aprofundar com perguntas de seguimento — a conversa lembra o contexto.
          </div>
        )}
      </div>
    </PageShell>
  );
}
