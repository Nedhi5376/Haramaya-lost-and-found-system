import { useEffect, useRef, useState } from "react";
import { ArrowRight, ClipboardCheck, FileText, History, Package, Search, Users, X } from "lucide-react";
import { useCommandSearch, useEscapeKey } from "@/hooks";

function CommandGroup({ label, entries, renderItem }) {
  if (entries.length === 0) return null;
  return (
    <>
      <div className="cmd-group-label">{label}</div>
      {entries.map(renderItem)}
    </>
  );
}

export default function CommandPalette({
  open,
  onClose,
  roleId,
  activeUserId,
  menu,
  items,
  reports,
  claims,
  users,
  audit,
  onNavigate,
  onOpenItem,
  onSelectOfficerTask,
}) {
  const [query, setQuery] = useState("");
  const inputRef = useRef(null);

  useEscapeKey(open, onClose);

  useEffect(() => {
    if (!open) {
      setQuery("");
      return;
    }
    const timer = setTimeout(() => inputRef.current?.focus(), 20);
    return () => clearTimeout(timer);
  }, [open]);

  const {
    filteredPages,
    filteredItems,
    filteredReports,
    filteredClaims,
    filteredUsers,
    filteredAudit,
    total,
  } = useCommandSearch({ query, roleId, activeUserId, menu, items, reports, claims, users, audit });

  if (!open) return null;

  return (
    <div className="cmd-backdrop" onClick={onClose} role="dialog" aria-modal="true" aria-label="Quick search">
      <div className="cmd-panel" onClick={(e) => e.stopPropagation()}>
        <div className="cmd-input-row">
          <Search size={18} className="text-muted" />
          <input
            ref={inputRef}
            className="cmd-input"
            placeholder="Jump to an authorized page or record..."
            value={query}
            onChange={(e) => setQuery(e.target.value)}
          />
          <button className="icon-btn" style={{ width: 28, height: 28, border: 0 }} onClick={onClose} aria-label="Close">
            <X size={16} />
          </button>
        </div>

        <div className="cmd-results">
          {total === 0 && (
            <div style={{ padding: 28, textAlign: "center" }} className="text-sm text-muted">
              No authorized results found for “{query}”.
            </div>
          )}

          <CommandGroup
            label="Navigation"
            entries={filteredPages}
            renderItem={(p) => {
              const Icon = p.icon;
              return (
                <button
                  key={p.id}
                  className="cmd-item"
                  onClick={() => {
                    onNavigate(p.id);
                    onClose();
                  }}
                >
                  <Icon size={16} className="text-muted" />
                  <span className="fw-600">{p.label}</span>
                  <ArrowRight size={14} className="cmd-item-sub" />
                </button>
              );
            }}
          />

          <CommandGroup
            label={roleId === "officer" ? "Desk Inventory" : "Found Items"}
            entries={filteredItems}
            renderItem={(it) => (
              <button
                key={it.id}
                className="cmd-item"
                onClick={() => {
                  if (roleId === "officer") {
                    const target = ["Awaiting intake", "Pending Verification"].includes(it.status)
                      ? "intake"
                      : "officer";
                    onSelectOfficerTask(target, it.id);
                  } else {
                    onOpenItem(it);
                  }
                  onClose();
                }}
              >
                <Package size={16} className="text-muted" />
                <span className="mono text-muted">{it.id}</span>
                <span className="fw-600 truncate">{it.title}</span>
                <span className="cmd-item-sub">{roleId === "officer" ? it.status : it.location}</span>
              </button>
            )}
          />

          <CommandGroup
            label="My Reports"
            entries={filteredReports}
            renderItem={(r) => (
              <button
                key={r.id}
                className="cmd-item"
                onClick={() => {
                  onNavigate("reports");
                  onClose();
                }}
              >
                <FileText size={16} className="text-muted" />
                <span className="mono text-muted">{r.id}</span>
                <span className="fw-600 truncate">{r.title}</span>
                <span className="cmd-item-sub">{r.status}</span>
              </button>
            )}
          />

          <CommandGroup
            label={roleId === "officer" ? "All Claims" : "My Claims"}
            entries={filteredClaims}
            renderItem={(c) => (
              <button
                key={c.id}
                className="cmd-item"
                onClick={() => {
                  if (roleId === "officer") {
                    onSelectOfficerTask(c.status === "Ready for pickup" ? "handover" : "review", c.id);
                  } else {
                    onNavigate("claims");
                  }
                  onClose();
                }}
              >
                <ClipboardCheck size={16} className="text-muted" />
                <span className="mono text-muted">{c.id}</span>
                <span className="fw-600 truncate">{c.itemTitle}</span>
                <span className="cmd-item-sub">{c.status}</span>
              </button>
            )}
          />

          <CommandGroup
            label="User Directory"
            entries={filteredUsers}
            renderItem={(u) => (
              <button
                key={u.id}
                className="cmd-item"
                onClick={() => {
                  onNavigate("users");
                  onClose();
                }}
              >
                <Users size={16} className="text-muted" />
                <span className="mono text-muted">{u.id}</span>
                <span className="fw-600 truncate">{u.name}</span>
                <span className="cmd-item-sub">{u.role}</span>
              </button>
            )}
          />

          <CommandGroup
            label="Audit Log"
            entries={filteredAudit}
            renderItem={(a) => (
              <button
                key={a.id}
                className="cmd-item"
                onClick={() => {
                  onNavigate("audit");
                  onClose();
                }}
              >
                <History size={16} className="text-muted" />
                <span className="mono text-muted">{a.id}</span>
                <span className="fw-600 truncate">{a.action}</span>
                <span className="cmd-item-sub">{a.actor}</span>
              </button>
            )}
          />
        </div>
      </div>
    </div>
  );
}
