import { useEffect, useState } from "react";

const API = import.meta.env.VITE_API_URL ?? "http://localhost:5000";

export default function Status() {
  const [api, setApi] = useState<string>("checking…");
  const [ai, setAi] = useState<string>("checking…");

  useEffect(() => {
    fetch(`${API}/api/status`).then(r => r.ok ? setApi("online") : setApi("offline")).catch(() => setApi("offline"));
    fetch("http://localhost:8000/health").then(r => r.ok ? setAi("online") : setAi("offline")).catch(() => setAi("offline"));
  }, []);

  return (
    <main style={{ fontFamily: "system-ui", padding: "2rem", maxWidth: 640 }}>
      <h1>AEI — Angola Election Intelligence</h1>
      <p>Plataforma pública de inteligência eleitoral — ciclo 2027.</p>
      <h2>Estado da plataforma</h2>
      <ul>
        <li>API .NET: <strong>{api}</strong></li>
        <li>Serviço IA: <strong>{ai}</strong></li>
      </ul>
      <p><em>Portal público — sem login. Administração em /admin (convite).</em></p>
    </main>
  );
}
