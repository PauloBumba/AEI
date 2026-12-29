import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router-dom";
import { PrimeReactProvider } from "primereact/api";
import { AppRouter } from "./router";
import { AuthProvider } from "./auth";
import { initTheme } from "./theme";

// Tema claro do PrimeReact — mesmo tema da referência InfraControl.
import "primereact/resources/themes/lara-light-blue/theme.css";
import "primereact/resources/primereact.min.css";
import "primeflex/primeflex.css";
import "primeicons/primeicons.css";

// Skin UniFi (copiada verbatim da referência) + páginas login/dashboard.
import "./styles.css";
import "./styles/prime-overrides.css";

// Aplica a preferência de tema antes do render para não piscar.
initTheme();

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <PrimeReactProvider>
      <BrowserRouter basename="/admin">
        <AuthProvider>
          <AppRouter />
        </AuthProvider>
      </BrowserRouter>
    </PrimeReactProvider>
  </StrictMode>,
);
