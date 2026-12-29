import { useState } from "react";
import { AlertTriangle, ArrowRight, Hash, Lock, Mail, User } from "lucide-react";
import { Button, Field } from "@/components/ui";
import { QUICK_DEMO_USER_IDS, ROLE_META } from "@/constants";
import { roleIdFromLabel } from "@/utils/rbac";
import AuthHero from "./components/AuthHero";
import DemoAccountPicker from "./components/DemoAccountPicker";

export default function AuthPage({ mode = "signin", users = [], onToggleMode, onSignIn, onSignUp }) {
  const isSignup = mode === "signup";
  const demoAccounts = QUICK_DEMO_USER_IDS.map((id) => users.find((u) => u.id === id)).filter(Boolean);

  const [selectedEmail, setSelectedEmail] = useState(demoAccounts[0]?.email || "yihune.baley@haramaya.edu.et");
  const [error, setError] = useState("");

  const selectedAccount = users.find((u) => u.email.toLowerCase() === selectedEmail.trim().toLowerCase());
  const selectedRoleId = selectedAccount ? roleIdFromLabel(selectedAccount.role) : "campus";

  const handleSubmit = (e) => {
    e.preventDefault();
    setError("");
    const f = e.target.elements;

    if (isSignup) {
      if (f.pw.value !== f.pw2.value) {
        setError("Passwords do not match. Please re-enter to confirm.");
        return;
      }
      const res = onSignUp({
        name: f.fullName.value,
        email: f.email.value,
        phoneNumber: f.phoneNumber?.value || "",
        department: f.dept?.value || "Student · Campus",
      });
      if (res?.error) setError(res.error);
      return;
    }

    const email = f.email.value.trim().toLowerCase();
    const matched = users.find((u) => u.email.toLowerCase() === email);
    if (!matched) {
      setError("No account found with that university email. Pick a demo account above or create a new account.");
      return;
    }
    if (matched.status !== "Active") {
      setError(`This account (${matched.id}) is currently inactive. Contact an administrator to reactivate access.`);
      return;
    }
    onSignIn(matched);
  };

  return (
    <div className="auth-shell">
      <AuthHero />

      <section className="auth-panel">
        <form className="auth-card" onSubmit={handleSubmit} key={mode}>
          <div className="stack-xs">
            <h2>{isSignup ? "Create your account" : "Sign in to campus desk"}</h2>
            <p className="text-sm text-muted">
              {isSignup
                ? "New self-registered accounts are created with Campus User permissions."
                : "Your assigned account role strictly controls which pages and data you can access."}
            </p>
          </div>

          {!isSignup && (
            <DemoAccountPicker
              demoAccounts={demoAccounts}
              selectedEmail={selectedEmail}
              onSelect={(email) => {
                setSelectedEmail(email);
                setError("");
              }}
            />
          )}

          {isSignup && (
            <>
              <div className="form-grid">
                <Field label="Full name" name="fullName" icon={User} placeholder="e.g. Abebe Kebede" required />
                <Field label="Phone number" name="phoneNumber" placeholder="+251911223344" required />
              </div>
              <Field label="Department" name="dept" icon={Hash} placeholder="e.g. Software Engineering" required />
            </>
          )}

          <Field
            label="University email"
            name="email"
            type="email"
            icon={Mail}
            placeholder="name@haramaya.edu.et"
            value={isSignup ? undefined : selectedEmail}
            onChange={isSignup ? undefined : (e) => { setSelectedEmail(e.target.value); setError(""); }}
            required
          />

          <div className={isSignup ? "form-grid" : "stack-md"}>
            <Field
              label="Password"
              name="pw"
              type="password"
              icon={Lock}
              placeholder="••••••••"
              minLength={isSignup ? 8 : undefined}
              defaultValue={isSignup ? "" : "demo1234"}
              required
            />
            {isSignup && (
              <Field
                label="Confirm password"
                name="pw2"
                type="password"
                icon={Lock}
                placeholder="Re-enter password"
                required
                onChange={() => setError("")}
              />
            )}
          </div>

          {error && (
            <div
              className="callout warn"
              style={{
                padding: "10px 12px",
                fontSize: 12.5,
                background: "var(--status-danger-bg)",
                borderColor: "rgba(201,59,59,0.25)",
                color: "var(--status-danger-fg)",
              }}
            >
              <AlertTriangle size={16} style={{ color: "var(--status-danger-dot)" }} />
              <span>{error}</span>
            </div>
          )}

          <div className="stack-sm">
            <Button type="submit" variant="primary" size="lg" block>
              {isSignup
                ? "Create Campus User account"
                : selectedAccount
                ? `Sign in as ${ROLE_META[selectedRoleId].label}`
                : "Sign in"}
              <ArrowRight size={16} />
            </Button>
            <Button
              type="button"
              variant="secondary"
              block
              onClick={() => {
                setError("");
                onToggleMode(isSignup ? "signin" : "signup");
              }}
            >
              {isSignup ? "Already registered? Sign in" : "New here? Create an account"}
            </Button>
          </div>
        </form>
      </section>
    </div>
  );
}
