import { Card, KeyValueList } from "@/components/ui";

export default function HandoverQueueSidebar({ ready, current, onSelect }) {
  return (
    <Card>
      <h3>Ready for pickup ({ready.length})</h3>
      <div className="stack-xs">
        {ready.map((c) => (
          <button
            key={c.id}
            type="button"
            className={`demo-role-btn ${c.id === current.id ? "active" : ""}`}
            onClick={() => onSelect(c)}
          >
            <div className="flex-1" style={{ minWidth: 0 }}>
              <strong style={{ fontSize: 13, display: "block" }}>{c.itemTitle}</strong>
              <span className="text-xs text-muted">
                {c.id} · {c.claimantName}
              </span>
            </div>
          </button>
        ))}
      </div>
      <div className="divider" />
      <KeyValueList
        rows={[
          ["Pickup spot", "Lost & Found Desk"],
          ["Claimant", current.claimantName],
          ["Approved note", current.decisionNote || "Verified"],
        ]}
      />
    </Card>
  );
}
