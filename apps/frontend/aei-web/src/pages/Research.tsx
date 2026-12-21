import { useRef, useState } from "react";
import { L } from "../theme";
import PageShell from "../components/ui/PageShell";
import { ErrorState, SourceChip } from "../components/ui/States";

type Citation = { type: string; id: number; snippet: string };
type Answer = {
  sessionId: number; answerId: number; answer: string;
  modelVersion: string; citations: Citation[];
};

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
  const [loading, setLoading] = useState(false);
  const [res, setRes] = useState<Answer | null>(null);
  const [err, setErr] = useState<string | null>(null);
  const anon = useRef(localStorage.getItem("aei:anon") ?? (() => {
    const id = crypto.randomUUID().slice(0, 16);
    localStorage.setItem("aei:anon", id);
    return id;
  })());

  async function ask(question: string) {
    if (!question.trim() || loading) return;
    setLoading(true); setErr(null); setRes(null);
    try {
      const r = await fetch(`${API}/api/research/ask`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ question: question.trim().slice(0, 500), anonymousId: anon.current }),
      });
      if (!r.ok) throw new Error(`HTTP ${r.status}`);
      setRes(await r.json());
    } catch {
      setErr("Não foi possível obter resposta. Tenta novamente dentro de momentos.");
    } finally { setLoading(false); }
  }

  return (
    <PageShell
      kicker="AI Research Desk · público · sem conta"
      title="Pergunta ao observatório"
      description="Respostas baseadas nos dados e documentos do AEI — eleições, províncias, candidatos, previsões e sinais — sempre com fonte citada. Quando o AEI não tem a informação, o sistema diz isso em vez de inventar."
      meta={<SourceChip source="Base de dados e documentos AEI" period="resposta em segundos" none={loading} />}
    >
      <div style={{ maxWidth: 780 }}>
        <form onSubmit={e => { e.preventDefault(); ask(q); }} style={{ display: "flex", gap: "0.5rem", marginBottom: "0.5rem" }}>
          <label className="aei-vh" htmlFor="research-q">A tua pergunta</label>
          <input
            id="research-q"
            value={q}
            onChange={e => setQ(e.target.value)}
            placeholder="Ex.: Quantas províncias tem Angola?"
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
        </form>
        <div style={{ fontSize: "0.7rem", color: L.faint, marginBottom: "1.4rem" }}>{q.length}/500</div>

        <div style={{ display: "flex", gap: "0.4rem", flexWrap: "wrap", marginBottom: "1.6rem" }}>
          {SUGGESTIONS.map(s => (
            <button key={s} type="button" onClick={() => { setQ(s); ask(s); }} style={{
              fontSize: "0.72rem", fontWeight: 600, padding: "0.45rem 0.8rem", borderRadius: 99,
              cursor: "pointer", minHeight: 36,
              border: `1px solid ${L.border}`, background: "var(--aei-surface)", color: "var(--aei-accent-text)",
            }}>{s}</button>
          ))}
        </div>

        {err && <ErrorState message={err} onRetry={() => ask(q)} />}

        {loading && (
          <div role="status" aria-live="polite" className="aei-state">
            <div className="aei-state-title">A pensar…</div>
            <p className="aei-state-msg">A consultar a base do AEI e a preparar a resposta com fontes.</p>
          </div>
        )}

        {res && !loading && (
          <section style={{ background: "var(--aei-surface)", border: `1px solid ${L.border}`, borderRadius: 12, padding: "1.15rem 1.3rem" }}>
            <div style={{ fontSize: "0.66rem", letterSpacing: "0.12em", textTransform: "uppercase", color: "var(--aei-muted)", fontWeight: 600 }}>
              Resposta · modelo {res.modelVersion}
            </div>
            <p style={{ fontSize: "0.95rem", lineHeight: 1.75, color: L.text, margin: "0.7rem 0 1rem", whiteSpace: "pre-wrap" }}>
              <Rich text={res.answer} />
            </p>
            {res.citations.length > 0 && (
              <div style={{ borderTop: `1px solid ${L.border}`, paddingTop: "0.9rem" }}>
                <div style={{ fontSize: "0.66rem", letterSpacing: "0.12em", textTransform: "uppercase", color: "var(--aei-muted)", fontWeight: 600 }}>
                  Fontes citadas ({res.citations.length})
                </div>
                <ul style={{ margin: "0.5rem 0 0", padding: 0, listStyle: "none" }}>
                  {res.citations.map((c, i) => (
                    <li key={i} style={{
                      fontSize: "0.8rem", color: L.muted, padding: "0.35rem 0",
                      borderBottom: i < res.citations.length - 1 ? `1px solid ${L.border}` : "none",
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

        {!res && !loading && !err && (
          <div style={{
            border: `1px dashed ${L.border}`, borderRadius: 12, background: "var(--aei-surface)",
            padding: "1.1rem 1.3rem", color: L.faint, fontSize: "0.85rem", lineHeight: 1.7,
          }}>
            Podes perguntar sobre qualquer tema — o sistema tenta primeiro os dados do AEI
            (resultados CNE, províncias, previsões, sondagens) e, se não encontrar,
            pesquisa na internet com a fonte sempre identificada.
          </div>
        )}
      </div>
    </PageShell>
  );
}
