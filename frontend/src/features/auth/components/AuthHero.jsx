import { Users } from "lucide-react";
import BrandLogo from "@/components/brand/BrandLogo";

export default function AuthHero() {
  return (
    <section className="auth-hero">
      <div className="auth-hero-inner row-nowrap" style={{ gap: 12 }}>
        <BrandLogo size={42} />
        <div>
          <div style={{ fontFamily: "var(--font-display)", fontWeight: 700, fontSize: 16 }}>
            Haramaya University
          </div>
          <div style={{ fontSize: 11, letterSpacing: "0.14em", color: "var(--hu-gold-400)", fontWeight: 700 }}>
            LOST &amp; FOUND SYSTEM
          </div>
        </div>
      </div>

      <div className="auth-hero-inner">
        <h1 className="auth-headline">
          Lost on campus?
          <br />
          <em>Find it back faster.</em>
        </h1>
        <p className="auth-sub">
          The unified digital desk for reporting missing belongings, matching found items with smart checks,
          verifying ownership claims, and recording secure campus handovers — with strict role-based workspaces.
        </p>

        <div className="auth-stats">
          <div className="auth-stat">
            <strong>79%</strong>
            <span>Recovery rate</span>
          </div>
          <div className="auth-stat">
            <strong>24h</strong>
            <span>Avg. review time</span>
          </div>
          <div className="auth-stat">
            <strong>3</strong>
            <span>RBAC roles</span>
          </div>
        </div>
      </div>

      <div className="auth-hero-inner text-xs" style={{ color: "rgba(215, 232, 223, 0.72)", display: "flex", alignItems: "center", gap: 8 }}>
        <Users size={14} />
        Student Affairs Directorate · Main Campus Desk · Open 08:30–17:00
      </div>
    </section>
  );
}
