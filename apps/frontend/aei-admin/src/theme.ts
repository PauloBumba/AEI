/**
 * Tema claro/escuro — copiado da referência InfraControl (`services/theme.ts`)
 * com a chave de persistência própria (`aei-admin.theme`) para não colidir
 * com o portal público. O efeito é o atributo `data-theme="dark"` no <html>:
 * o bloco `[data-theme="dark"]` do styles.css redeclara as variáveis `--uni-*`.
 */
export type Theme = "light" | "dark";

export const THEME_STORAGE_KEY = "aei-admin.theme";

/** Lê a preferência gravada; sem gravação (ou storage bloqueado) = claro. */
export function readStoredTheme(): Theme {
  try {
    return localStorage.getItem(THEME_STORAGE_KEY) === "dark" ? "dark" : "light";
  } catch {
    return "light";
  }
}

/** Aplica o tema no documento (atributo + `color-scheme` dos controles nativos). */
export function applyTheme(theme: Theme): void {
  const root = document.documentElement;
  if (theme === "dark") root.setAttribute("data-theme", "dark");
  else root.removeAttribute("data-theme");
  root.style.colorScheme = theme;
}

/** Alterna, persiste e aplica. Devolve o tema resultante para o chamador. */
export function toggleTheme(current: Theme): Theme {
  const next: Theme = current === "dark" ? "light" : "dark";
  try {
    localStorage.setItem(THEME_STORAGE_KEY, next);
  } catch {
    // Sem persistência o toggle ainda funciona na sessão corrente.
  }
  applyTheme(next);
  return next;
}

/** No boot: aplica a preferência gravada antes do primeiro render. */
export function initTheme(): void {
  applyTheme(readStoredTheme());
}
