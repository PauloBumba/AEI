import { useCallback, useEffect, useState, type ReactNode } from "react";
import { apiGet } from "../api";

/**
 * Carregamento de um endpoint — matriz §6.1 (loading · ok · empty · error).
 * `loading` é derivado (data e error ainda nulos), sem setState síncrono
 * dentro do efeito; o refresh do topbar (`aei-admin:refresh`) refaz o GET.
 */
export function useApi<T>(path: string | null): {
  data: T | null;
  error: string | null;
  loading: boolean;
  retry: () => void;
} {
  // Resultado marcado com o path que o produziu: path novo com resultado
  // velho conta como loading, sem setState síncrono no corpo do efeito.
  const [loaded, setLoaded] = useState<{
    path: string;
    data: T | null;
    error: string | null;
  } | null>(null);
  const [attempt, setAttempt] = useState(0);

  const retry = useCallback(() => {
    setLoaded(null);
    setAttempt((value) => value + 1);
  }, []);

  useEffect(() => {
    if (!path) return;
    let alive = true;

    const run = () => {
      apiGet<T>(path)
        .then((result) => {
          if (!alive) return;
          setLoaded({ path, data: result, error: null });
        })
        .catch((caught: unknown) => {
          if (!alive) return;
          setLoaded({
            path,
            data: null,
            error:
              caught instanceof Error
                ? caught.message
                : "Não foi possível falar com o servidor.",
          });
        });
    };

    run();
    const onRefresh = () => {
      setLoaded(null);
      setAttempt((value) => value + 1);
    };
    window.addEventListener("aei-admin:refresh", onRefresh);
    return () => {
      alive = false;
      window.removeEventListener("aei-admin:refresh", onRefresh);
    };
  }, [path, attempt]);

  const fresh = loaded !== null && loaded.path === path;
  const data = fresh ? loaded.data : null;
  const error = fresh ? loaded.error : null;
  const loading = !fresh;

  return { data, error, loading, retry };
}

/** Painel branco padrão (mesmo esqueleto da referência). */
export function Panel({
  title,
  action,
  children,
}: {
  title?: string;
  action?: ReactNode;
  children: ReactNode;
}) {
  return (
    <div className="uni-panel">
      {(title || action) && (
        <div className="uni-panel-header">
          <h2>{title}</h2>
          {action}
        </div>
      )}
      <div className="uni-panel-body">{children}</div>
    </div>
  );
}

/** Estado vazio honesto (`uni-page-empty` da skin). */
export function EmptyState({
  icon = "pi pi-inbox",
  title,
  text,
}: {
  icon?: string;
  title: string;
  text?: string;
}) {
  return (
    <div className="uni-page-empty">
      <i className={icon} />
      <h2>{title}</h2>
      {text && <p>{text}</p>}
    </div>
  );
}

/** Número no padrão pt-AO (milhares com ponto). */
export function fmtInt(value: number): string {
  return value.toLocaleString("pt-AO");
}

/** Percentagem com 1 casa decimal. */
export function fmtPct(value: number): string {
  return `${value.toFixed(1).replace(".", ",")}%`;
}

/** Data/hora curta em pt. */
export function fmtDateTime(value: string | null | undefined): string {
  if (!value) return "—";
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return "—";
  return date.toLocaleString("pt-PT", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

/** Idade em horas/dias a partir de uma data ISO. */
export function ageLabel(iso: string | null | undefined): string {
  if (!iso) return "—";
  const ms = Date.now() - new Date(iso).getTime();
  if (Number.isNaN(ms)) return "—";
  const hours = ms / 3_600_000;
  if (hours < 1) return `${Math.max(1, Math.round(hours * 60))} min`;
  if (hours < 48) return `${Math.round(hours)} h`;
  return `${Math.round(hours / 24)} d`;
}
