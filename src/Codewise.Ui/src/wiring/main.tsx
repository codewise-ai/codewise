import { StrictMode } from "react";
import { createRoot } from "react-dom/client";

import App from "./App";
import { ThemeProvider } from "@/modules/shared/presentation/theme/ThemeProvider";
import { setupApp } from "./setupApp";
import "./style.css";

const rootElement = document.getElementById("root");

if (!rootElement) {
  throw new Error("The React root element was not found.");
}

async function bootstrap(): Promise<void> {
  const modules = await setupApp();

  createRoot(rootElement!).render(
    <StrictMode>
      <ThemeProvider>
        <App modules={modules} />
      </ThemeProvider>
    </StrictMode>,
  );
}

void bootstrap();
