/** Cliente HTTP mínimo do admin: leituras públicas e chamadas autenticadas. */
import { API_BASE, authHeaders } from "./auth";

export async function apiGet<T>(path: string): Promise<T> {
  const res = await fetch(`${API_BASE}${path}`);
  if (!res.ok) throw new Error(`HTTP ${res.status} em ${path}`);
  return (await res.json()) as T;
}

export async function adminGet<T>(path: string): Promise<T> {
  const res = await fetch(`${API_BASE}${path}`, { headers: authHeaders() });
  if (res.status === 401) throw new Error("Sessão expirada. Entre novamente.");
  if (!res.ok) throw new Error(`HTTP ${res.status} em ${path}`);
  return (await res.json()) as T;
}

/** Envelopes ApiResponse<T> da API (.NET) → extrai `data`. */
export async function apiData<T>(path: string): Promise<T> {
  const body = await apiGet<{ data?: T } | T>(path);
  if (body && typeof body === "object" && "data" in body) {
    return (body as { data?: T }).data as T;
  }
  return body as T;
}
