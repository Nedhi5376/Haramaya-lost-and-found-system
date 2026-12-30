import { PackageCheck, ShieldCheck, User } from "lucide-react";
import { Badge } from "@/components/ui";
import { ROLE_META } from "@/constants";
import { roleIdFromLabel } from "@/utils/rbac";

const ROLE_ICON = {
  campus: User,
  officer: PackageCheck,
  admin: ShieldCheck,
};

export default function DemoAccountPicker({ demoAccounts, selectedEmail, onSelect }) {
  return (
    <div className="stack-xs">
      <span className="field-label">Quick demo accounts</span>
      <div className="demo-role-grid">
        {demoAccounts.map((acct) => {
          const rId = roleIdFromLabel(acct.role);
          const Icon = ROLE_ICON[rId] || User;
          const active = selectedEmail.toLowerCase() === acct.email.toLowerCase();
          return (
            <button
              type="button"
              key={acct.id}
              className={`demo-role-btn ${active ? "active" : ""}`}
              onClick={() => onSelect(acct.email)}
            >
              <div className="demo-role-icon">
                <Icon size={16} />
              </div>
              <div className="flex-1" style={{ minWidth: 0 }}>
                <div className="row-between" style={{ gap: 6 }}>
                  <strong style={{ fontSize: 13 }}>{acct.name}</strong>
                  <Badge
                    status={acct.status === "Active" ? undefined : "Inactive"}
                    tone={rId === "admin" ? "info" : rId === "officer" ? "warn" : "success"}
                  >
                    {ROLE_META[rId].shortLabel}
                  </Badge>
                </div>
                <div className="text-xs text-muted truncate">{acct.email}</div>
              </div>
            </button>
          );
        })}
      </div>
    </div>
  );
}
