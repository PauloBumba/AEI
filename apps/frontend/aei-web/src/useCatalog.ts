import { useEffect, useState } from "react";
import { api } from "./theme";

/* Hook dos catálogos públicos /api/catalog/* — implementa a matriz §6.1:
   loading (skeleton) · ok (lista + SourceChip) · empty ("Sem dados carregados")
   · error (retry) · partial (cobertura declarada nos próprios itens). */

export type Catalog<T> = { updatedAt: string; items: T[] };

export type CatalogState<T> = {
  data: Catalog<T> | null;
  failed: boolean;
  retry: () => void;
};

export function useCatalog<T>(path: string): CatalogState<T> {
  const [data, setData] = useState<Catalog<T> | null>(null);
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let alive = true;
    api<Catalog<T>>(path).then(d => {
      if (!alive) return;
      if (d && Array.isArray(d.items)) {
        setData(d);
        setFailed(false);
      } else {
        setFailed(true);
      }
    });
    return () => { alive = false; };
  }, [path, attempt]);

  const retry = () => {
    setData(null);
    setFailed(false);
    setAttempt(a => a + 1);
  };

  return { data, failed: failed && data === null, retry };
}
