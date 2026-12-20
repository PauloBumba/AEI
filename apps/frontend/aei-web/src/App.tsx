import { BrowserRouter, Route, Routes } from "react-router-dom";
import Layout from "./components/Layout";
import Home from "./pages/Home";
import Historia from "./pages/Historia";
import Resultados from "./pages/Resultados";
import Sinais from "./pages/Sinais";
import Previsoes from "./pages/Previsoes";
import Ciclo2027 from "./pages/Ciclo2027";
import Pesquisas from "./pages/Pesquisas";
import Research from "./pages/Research";
import Static from "./pages/Static";
import EmBreve from "./pages/EmBreve";

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route element={<Layout />}>
          <Route path="/" element={<Home />} />
          <Route path="/historia" element={<Historia />} />
          <Route path="/eleicoes" element={<EmBreve area="Eleições" />} />
          <Route path="/eleicoes/:id" element={<EmBreve area="Eleições" />} />
          <Route path="/resultados" element={<Resultados />} />
          <Route path="/partidos" element={<EmBreve area="Partidos" />} />
          <Route path="/candidatos" element={<EmBreve area="Candidatos" />} />
          <Route path="/acontecimentos" element={<EmBreve area="Acontecimentos" />} />
          <Route path="/documentos" element={<EmBreve area="Documentos" />} />
          <Route path="/geografia" element={<EmBreve area="Geografia eleitoral" />} />
          <Route path="/pesquisas" element={<Pesquisas />} />
          <Route path="/indicadores" element={<EmBreve area="Indicadores" />} />
          <Route path="/previsoes" element={<Previsoes />} />
          <Route path="/fontes" element={<Static kind="fontes" />} />
          <Route path="/metodologia" element={<Static kind="metodologia" />} />
          <Route path="/sobre" element={<Static kind="sobre" />} />
          <Route path="/research" element={<Research />} />
          {/* ciclo 2027 */}
          <Route path="/2027" element={<Ciclo2027 />} />
          <Route path="/2027/sinais" element={<Sinais />} />
          <Route path="/2027/previsoes" element={<Previsoes />} />
          <Route path="/2027/candidatos" element={<EmBreve area="Candidatos 2027" />} />
          <Route path="/2027/partidos" element={<EmBreve area="Partidos 2027" />} />
          <Route path="/2027/territorios" element={<EmBreve area="Territórios" />} />
          <Route path="/2027/resultados" element={<EmBreve area="Resultados 2027" />} />
          <Route path="/2027/propostas" element={<EmBreve area="Propostas" />} />
          <Route path="/2027/declaracoes" element={<EmBreve area="Declarações" />} />
          <Route path="/2027/cronologia" element={<EmBreve area="Cronologia" />} />
          <Route path="*" element={<EmBreve area="Página" />} />
        </Route>
      </Routes>
    </BrowserRouter>
  );
}
