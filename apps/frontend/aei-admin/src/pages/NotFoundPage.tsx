import { useNavigate } from "react-router-dom";
import { EmptyState } from "./common";

/** Rota fora do menu (§3.3) — 404 honesto dentro do shell. */
export function NotFoundPage() {
  const navigate = useNavigate();
  return (
    <div className="uni-dash-page">
      <div className="uni-panel">
        <div className="uni-panel-body">
          <EmptyState
            icon="pi pi-question-circle"
            title="Página não encontrada"
            text="Esta rota não existe no ambiente administrativo."
          />
          <div style={{ textAlign: "center", marginTop: 8 }}>
            <button
              type="button"
              className="uni-btn uni-btn-primary"
              onClick={() => navigate("/")}
            >
              <i className="pi pi-home" /> Voltar à visão geral
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
