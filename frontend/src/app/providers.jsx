import { BrowserRouter } from "react-router-dom";
import { ErrorBoundary } from "@/components/ui";
import { AuthProvider } from "@/context/AuthContext";
import { ReferenceDataProvider } from "@/context/ReferenceDataContext";
import { StoreProvider } from "@/context/StoreContext";
import { ToastProvider } from "@/context/ToastContext";

/**
 * Root application providers composed in one place.
 */
export default function AppProviders({ children }) {
  return (
    <ErrorBoundary>
      <BrowserRouter>
        <ToastProvider>
          <StoreProvider>
            <AuthProvider>
              <ReferenceDataProvider>{children}</ReferenceDataProvider>
            </AuthProvider>
          </StoreProvider>
        </ToastProvider>
      </BrowserRouter>
    </ErrorBoundary>
  );
}
