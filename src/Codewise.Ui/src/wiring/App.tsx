import { BrowserRouter } from "react-router-dom";

import AppRoutes from "./routes";
import type { AppModules } from "./setupApp";

export default function App({ modules }: { modules: AppModules }) {
  return (
    <BrowserRouter>
      <AppRoutes modules={modules} />
    </BrowserRouter>
  );
}
