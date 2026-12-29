import { BrowserRouter, Route, Routes } from "react-router-dom";
import Layout from "./components/Layout";
import Home from "./pages/Home";
import Historia from "./pages/Historia";
import Eleicoes from "./pages/Eleicoes";
import Resultados from "./pages/Resultados";
import Partidos from "./pages/Partidos";
import Candidatos from "./pages/Candidatos";
import PartidoDetalhe from "./pages/PartidoDetalhe";
import CandidatoDetalhe from "./pages/CandidatoDetalhe";
import Geografia from "./pages/Geografia";
import Sinais from "./pages/Sinais";
import Previsoes from "./pages/Previsoes";
import Ciclo2027 from "./pages/Ciclo2027";
import Pesquisas from "./pages/Pesquisas";
import Research from "./pages/Research";
import Static from "./pages/Static";
import {
  Acontecimentos, Candidatos2027, Cronologia2027, Declaracoes2027,
  Documentos, Indicadores, NaoEncontrada, Partidos2027, Propostas2027, Resultados2027,
  DocumentoDetalhe, AcontecimentoDetalhe,
} from "./pages/RoadmapPages";

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route element={<Layout />}>
          <Route path="/" element={<Home />} />
          <Route path="/historia" element={<Historia />} />
          <Route path="/eleicoes" element={<Eleicoes />} />
          <Route path="/eleicoes/:id" element={<Eleicoes />} />
          <Route path="/resultados" element={<Resultados />} />
          <Route path="/partidos" element={<Partidos />} />
          <Route path="/partidos/:slug" element={<PartidoDetalhe />} />
          <Route path="/candidatos" element={<Candidatos />} />
          <Route path="/candidatos/:slug" element={<CandidatoDetalhe />} />
          <Route path="/acontecimentos" element={<Acontecimentos />} />
          <Route path="/acontecimentos/:id" element={<AcontecimentoDetalhe />} />
          <Route path="/documentos" element={<Documentos />} />
          <Route path="/documentos/:id" element={<DocumentoDetalhe />} />
          <Route path="/geografia" element={<Geografia />} />
          <Route path="/pesquisas" element={<Pesquisas />} />
          <Route path="/indicadores" element={<Indicadores />} />
          <Route path="/previsoes" element={<Previsoes />} />
          <Route path="/fontes" element={<Static kind="fontes" />} />
          <Route path="/metodologia" element={<Static kind="metodologia" />} />
          <Route path="/sobre" element={<Static kind="sobre" />} />
          <Route path="/research" element={<Research />} />
          {/* ciclo 2027 */}
          <Route path="/2027" element={<Ciclo2027 />} />
          <Route path="/2027/sinais" element={<Sinais />} />
          <Route path="/2027/previsoes" element={<Previsoes />} />
          <Route path="/2027/candidatos" element={<Candidatos2027 />} />
          <Route path="/2027/partidos" element={<Partidos2027 />} />
          <Route path="/2027/territorios" element={<Geografia />} />
          <Route path="/2027/resultados" element={<Resultados2027 />} />
          <Route path="/2027/propostas" element={<Propostas2027 />} />
          <Route path="/2027/declaracoes" element={<Declaracoes2027 />} />
          <Route path="/2027/cronologia" element={<Cronologia2027 />} />
          <Route path="*" element={<NaoEncontrada />} />
        </Route>
      </Routes>
    </BrowserRouter>
  );
}
