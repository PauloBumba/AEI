import type { ReactNode } from "react";

/* Matriz de estados obrigatória (§6.1): loading · ok (SourceChip) · empty · error+retry · partial */

export function Skeleton({ height = 16, width = "100%", mb = 8 }: { height?: number; width?: string | number; mb?: number }) {
  return <div className="aei-skel" style={{ height, width, marginBottom: mb }} aria-hidden />;
}

export function SkeletonLines({ lines = 3 }: { lines?: number }) {
  return (
    <div aria-hidden>
      {Array.from({ length: lines }, (_, i) => (
        <Skeleton key={i} width={i === lines - 1 ? "60%" : "100%"} />
      ))}
    </div>
  );
}

export function LoadingBlock({ label = "A carregar dados…", lines = 3 }: { label?: string; lines?: number }) {
  return (
    <div role="status" aria-live="polite" style={{ padding: "0.4rem 0" }}>
      <span className="aei-source aei-source-none" style={{ marginBottom: "0.7rem", display: "inline-flex" }}>{label}</span>
      <SkeletonLines lines={lines} />
    </div>
  );
}

export function EmptyState({
  title = "Sem dados carregados",
  message,
  action,
}: { title?: string; message?: string; action?: ReactNode }) {
  return (
    <div className="aei-state" role="status">
      <div className="aei-state-title">{title}</div>
      {message && <p className="aei-state-msg">{message}</p>}
      {action && <div style={{ marginTop: "0.9rem" }}>{action}</div>}
    </div>
  );
}

export function ErrorState({
  message = "Não foi possível carregar os dados.",
  onRetry,
}: { message?: string; onRetry?: () => void }) {
  return (
    <div className="aei-state" role="alert">
      <div className="aei-state-title" style={{ color: "var(--aei-red)" }}>Falha ao carregar</div>
      <p className="aei-state-msg">{message}</p>
      {onRetry && (
        <button type="button" className="aei-btn" style={{ marginTop: "0.9rem" }} onClick={onRetry}>
          <i className="pi pi-refresh" aria-hidden /> Tentar de novo
        </button>
      )}
    </div>
  );
}

/* Cobertura declarada: "dados disponíveis para X de Y" (§6.1 partial) */
export function PartialNotice({ available, total, noun = "resultados" }: { available: number; total: number; noun?: string }) {
  if (total <= 0 || available >= total) return null;
  return (
    <p className="aei-partial">
      <i className="pi pi-info-circle" aria-hidden />
      Dados disponíveis para {available} de {total} {noun} — a cobertura aumenta com a ingestão.
    </p>
  );
}

/* SourceChip: fonte + período + atualização (§6.1 estado ok) */
export function SourceChip({
  source,
  period,
  updated,
  none,
}: { source: string; period?: string; updated?: string; none?: boolean }) {
  const parts = [source, period, updated && `atual. ${updated}`].filter(Boolean).join(" · ");
  return (
    <span className={none ? "aei-source aei-source-none" : "aei-source"} title={`Fonte: ${source}`}>
      {parts}
    </span>
  );
}

export function Panel({ title, meta, kicker, children, style }: {
  title?: string; meta?: ReactNode; kicker?: string; children: ReactNode; style?: React.CSSProperties;
}) {
  return (
    <section className="aei-panel" style={style}>
      {(title || meta) && (
        <header className="flex flex-wrap align-items-center justify-content-between" style={{ gap: "0.5rem", marginBottom: "0.85rem" }}>
          <div>
            {kicker && <div style={{ fontSize: "0.64rem", fontWeight: 700, letterSpacing: "0.13em", textTransform: "uppercase", color: "var(--aei-accent-text)" }}>{kicker}</div>}
            {title && <h2 style={{ fontSize: "1.02rem", fontWeight: 720, letterSpacing: "-0.01em", margin: kicker ? "0.3rem 0 0" : 0 }}>{title}</h2>}
          </div>
          {meta}
        </header>
      )}
      {children}
    </section>
  );
}
