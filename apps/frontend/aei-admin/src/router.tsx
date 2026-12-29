import { Navigate, Outlet, Route, Routes, useLocation } from "react-router-dom";
import { useAuth } from "./auth";
import { AdminShell } from "./components/layout/AppLayout";
import { LoginPage } from "./pages/LoginPage";
import { DashboardPage } from "./pages/DashboardPage";
import { EleicoesPage } from "./pages/EleicoesPage";
import { ResultadosPage } from "./pages/ResultadosPage";
import { PartidosPage } from "./pages/PartidosPage";
import { CandidatosPage } from "./pages/CandidatosPage";
import { DocumentosPage } from "./pages/DocumentosPage";
import { FontesPage } from "./pages/FontesPage";
import { GeografiaPage } from "./pages/GeografiaPage";
import { ConectoresPage } from "./pages/ConectoresPage";
import { ColetaPage } from "./pages/ColetaPage";
import { ProcessamentoPage } from "./pages/ProcessamentoPage";
import { PrevisoesPage } from "./pages/PrevisoesPage";
import { ModelosPage } from "./pages/ModelosPage";
import { MonitoramentoPage } from "./pages/MonitoramentoPage";
import { IaPage } from "./pages/IaPage";
import { RagPage } from "./pages/RagPage";
import { UtilizadoresPage } from "./pages/UtilizadoresPage";
import { PermissoesPage } from "./pages/PermissoesPage";
import { AuditoriaPage } from "./pages/AuditoriaPage";
import { SistemaPage } from "./pages/SistemaPage";
import { NotFoundPage } from "./pages/NotFoundPage";

/** Exige sessão (§2.2: sem acesso público ao ambiente administrativo). */
function RequireAuth() {
  const { token } = useAuth();
  const location = useLocation();
  if (!token) return <Navigate to="/login" replace state={{ from: location }} />;
  return <Outlet />;
}

export function AppRouter() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<RequireAuth />}>
        <Route
          element={
            <AdminShell>
              <Outlet />
            </AdminShell>
          }
        >
          <Route index element={<DashboardPage />} />
          <Route path="eleicoes" element={<EleicoesPage />} />
          <Route path="resultados" element={<ResultadosPage />} />
          <Route path="partidos" element={<PartidosPage />} />
          <Route path="candidatos" element={<CandidatosPage />} />
          <Route path="documentos" element={<DocumentosPage />} />
          <Route path="fontes" element={<FontesPage />} />
          <Route path="geografia" element={<GeografiaPage />} />
          <Route path="conectores" element={<ConectoresPage />} />
          <Route path="coleta" element={<ColetaPage />} />
          <Route path="processamento" element={<ProcessamentoPage />} />
          <Route path="previsoes" element={<PrevisoesPage />} />
          <Route path="modelos" element={<ModelosPage />} />
          <Route path="monitoramento" element={<MonitoramentoPage />} />
          <Route path="ia" element={<IaPage />} />
          <Route path="rag" element={<RagPage />} />
          <Route path="utilizadores" element={<UtilizadoresPage />} />
          <Route path="permissoes" element={<PermissoesPage />} />
          <Route path="auditoria" element={<AuditoriaPage />} />
          <Route path="sistema" element={<SistemaPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Route>
    </Routes>
  );
}
