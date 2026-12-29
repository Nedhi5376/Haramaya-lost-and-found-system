/**
 * Centralized Vite environment configuration.
 */
export const ENV = {
  API_BASE_URL: (import.meta.env.VITE_API_BASE_URL || "/api").replace(/\/+$/, ""),
  USE_MOCK_API: String(import.meta.env.VITE_USE_MOCK_API ?? "true") !== "false",
};
