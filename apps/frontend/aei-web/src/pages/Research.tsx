import { useRef, useState } from "react";
import { L, cardL, microL, pageLight, wrap } from "../theme";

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
    <main style={pageLight}><div style={wrap}>
      <div style={{ maxWidth: 780, margin: "0 auto" }}>
        <div style={microL}>AI Research Desk · público · sem conta</div>
        <h1 style={{ fontSize: "1.5rem", margin: "0.4rem 0 0.5rem", color: L.text }}>
          Pergunta ao observatório
        </h1>
        <p style={{ color: L.muted, fontSize: "0.9rem", lineHeight: 1.7, marginBottom: "1.4rem" }}>
          Respostas baseadas nos dados e documentos do AEI — eleições, províncias, candidatos,
          previsões e sinais — sempre com fonte citada. Quando o AEI não tem a informação,
          o sistema diz isso em vez de inventar.
        </p>

        <div style={{ display: "flex", gap: "0.5rem", marginBottom: "0.8rem" }}>
          <input
            value={q}
            onChange={e => setQ(e.target.value)}
            onKeyDown={e => e.key === "Enter" && ask(q)}
            placeholder="Ex.: Quantas províncias tem Angola?"
            maxLength={500}
            aria-label="A tua pergunta"
            style={{
              flex: 1, padding: "0.7rem 0.9rem", fontSize: "0.92rem",
              border: `1px solid ${L.border}`, borderRadius: 10, background: "#fff",
              color: L.text, outline: "none",
            }}
          />
          <button
            onClick={() => ask(q)}
            disabled={loading || !q.trim()}
            style={{
              padding: "0.7rem 1.3rem", borderRadius: 10, border: "none", cursor: "pointer",
              background: L.blue, color: "#fff", fontWeight: 600, fontSize: "0.9rem",
              opacity: loading || !q.trim() ? 0.55 : 1,
            }}
          >{loading ? "A pensar…" : "Perguntar"}</button>
        </div>
        <div style={{ ...microL, marginBottom: "1.6rem" }}>{q.length}/500</div>

        <div style={{ display: "flex", gap: "0.4rem", flexWrap: "wrap", marginBottom: "1.6rem" }}>
          {SUGGESTIONS.map(s => (
            <button key={s} onClick={() => { setQ(s); ask(s); }} style={{
              ...microL, padding: "0.35rem 0.75rem", borderRadius: 99, cursor: "pointer",
              border: `1px solid ${L.border}`, background: L.surface, color: L.blue,
            }}>{s}</button>
          ))}
        </div>

        {err && (
          <div style={{ ...cardL, borderColor: "#d9a441", color: "#8a5a00" }}>{err}</div>
        )}

        {res && (
          <div style={cardL}>
            <div style={microL}>Resposta · modelo {res.modelVersion}</div>
            <p style={{ fontSize: "0.95rem", lineHeight: 1.75, color: L.text, margin: "0.7rem 0 1rem", whiteSpace: "pre-wrap" }}>
              <Rich text={res.answer} />
            </p>
            {res.citations.length > 0 && (
              <div style={{ borderTop: `1px solid ${L.border}`, paddingTop: "0.9rem" }}>
                <div style={microL}>Fontes citadas ({res.citations.length})</div>
                <ul style={{ margin: "0.5rem 0 0", padding: 0, listStyle: "none" }}>
                  {res.citations.map((c, i) => (
                    <li key={i} style={{
                      fontSize: "0.8rem", color: L.muted, padding: "0.35rem 0",
                      borderBottom: i < res.citations.length - 1 ? `1px solid ${L.border}` : "none",
                    }}>
                      <span style={{
                        display: "inline-block", padding: "0.1rem 0.5rem", borderRadius: 6,
                        background: L.blueSoft, color: L.blue, fontWeight: 600, marginRight: "0.5rem",
                      }}>{c.type} #{c.id}</span>
                      {c.snippet}
                    </li>
                  ))}
                </ul>
              </div>
            )}
          </div>
        )}

        {!res && !loading && !err && (
          <div style={{ ...cardL, color: L.faint, fontSize: "0.85rem" }}>
            Podes perguntar sobre qualquer tema — o sistema tenta primeiro os dados do AEI
            (resultados CNE, províncias, previsões, sondagens) e, se não encontrar,
            pesquisa na internet com a fonte sempre identificada.
          </div>
        )}
      </div>
    </div></main>
  );
}
