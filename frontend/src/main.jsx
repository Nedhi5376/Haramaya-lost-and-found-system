import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import "./styles/tokens.css";
import "./styles/base.css";
import "./styles/layout.css";
import "./styles/primitives.css";
import "./styles/forms-tables.css";
import "./styles/feedback.css";
import "./styles/overlays.css";
import "./styles/widgets.css";
import "./styles/charts.css";
import "./styles/pages.css";
import App from "./app/App";

createRoot(document.getElementById("root")).render(
  <StrictMode>
    <App />
  </StrictMode>
);
