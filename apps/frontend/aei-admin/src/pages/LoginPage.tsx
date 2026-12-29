import { useState, type FormEvent } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "../auth";
import { Logo } from "../components/ui/Logo";

/**
 * Login administrativo — mesma estrutura/estilo (`uni-login-*`) da
 * referência InfraControl, adaptado ao AEI: só e-mail+senha contra
 * `POST /api/admin/login` (§2.2: sem registo público, sem MFA/Google).
 */
export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const from =
    (location.state as { from?: { pathname?: string } } | null)?.from
      ?.pathname ?? "/";

  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setPending(true);
    setError(null);
    try {
      await login(email.trim(), password);
      setPassword("");
      navigate(from, { replace: true });
    } catch (caught) {
      setError(
        caught instanceof Error
          ? caught.message
          : "Não foi possível entrar agora.",
      );
      setPassword("");
    } finally {
      setPending(false);
    }
  };

  return (
    <div className="uni-login">
      <div className="uni-login-card">
        <div className="uni-login-brand">
          <div className="uni-login-logo">
            <Logo size={32} />
          </div>
          <h1>AEI Admin</h1>
          <p>Observatório eleitoral · ambiente administrativo</p>
        </div>

        {error && (
          <div className="uni-login-alert" role="alert">
            <i className="pi pi-exclamation-circle" />
            <span>{error}</span>
            <button
              type="button"
              onClick={() => setError(null)}
              aria-label="Fechar aviso"
            >
              <i className="pi pi-times" />
            </button>
          </div>
        )}

        <form className="uni-login-form" onSubmit={handleSubmit}>
          <label className="uni-login-label" htmlFor="login-email">
            E-mail
          </label>
          <input
            id="login-email"
            className="uni-login-input"
            type="email"
            name="email"
            autoComplete="username"
            placeholder="voce@aei.ao"
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            disabled={pending}
            required
          />

          <label className="uni-login-label" htmlFor="login-password">
            Senha
          </label>
          <div className="uni-login-password">
            <input
              id="login-password"
              className="uni-login-input"
              type={showPassword ? "text" : "password"}
              name="password"
              autoComplete="current-password"
              placeholder="••••••••"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              disabled={pending}
              required
            />
            <button
              type="button"
              onClick={() => setShowPassword((v) => !v)}
              aria-label={showPassword ? "Ocultar senha" : "Mostrar senha"}
            >
              <i className="pi pi-eye" />
            </button>
          </div>

          <button className="uni-login-submit" type="submit" disabled={pending}>
            {pending ? (
              <i className="pi pi-spin pi-spinner" />
            ) : (
              <i className="pi pi-sign-in" />
            )}
            <span>{pending ? "Entrando…" : "Entrar"}</span>
          </button>
        </form>

        <div className="uni-login-footer">
          <a className="uni-login-link" href="http://localhost:5173/">
            <i className="pi pi-arrow-left" /> Voltar ao portal público
          </a>
        </div>
      </div>
    </div>
  );
}
