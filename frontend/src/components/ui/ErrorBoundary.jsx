import { Component } from "react";
import { AlertTriangle, RotateCcw } from "lucide-react";
import Button from "./Button";

/**
 * Catches unexpected React render errors and shows a recoverable fallback card.
 */
export default class ErrorBoundary extends Component {
  constructor(props) {
    super(props);
    this.state = { hasError: false };
  }

  static getDerivedStateFromError() {
    return { hasError: true };
  }

  componentDidCatch(error, info) {
    if (import.meta.env.DEV) {
      // eslint-disable-next-line no-console
      console.error("ErrorBoundary caught an error:", error, info);
    }
  }

  handleReset = () => {
    this.setState({ hasError: false });
    if (this.props.onReset) this.props.onReset();
  };

  render() {
    if (this.state.hasError) {
      return (
        <div
          className="card pad-lg"
          role="alert"
          style={{ maxWidth: 520, margin: "64px auto", textAlign: "center", display: "grid", gap: 14 }}
        >
          <div style={{ display: "grid", placeItems: "center", color: "var(--status-danger-fg)" }}>
            <AlertTriangle size={36} />
          </div>
          <h2>Something went wrong</h2>
          <p className="text-sm text-muted">
            An unexpected display error occurred. Your saved data has not been lost.
          </p>
          <div className="row" style={{ justifyContent: "center" }}>
            <Button variant="primary" onClick={this.handleReset}>
              <RotateCcw size={15} /> Try again
            </Button>
          </div>
        </div>
      );
    }

    return this.props.children;
  }
}
