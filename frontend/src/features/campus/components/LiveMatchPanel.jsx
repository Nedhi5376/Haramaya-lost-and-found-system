import { Sparkles } from "lucide-react";
import { Button, Card } from "@/components/ui";
import ItemVisual from "@/components/items/ItemVisual";

export default function LiveMatchPanel({ isLost, liveMatches, onOpenItem }) {
  if (!isLost) {
    return (
      <Card>
        <h3>What happens next?</h3>
        <div className="stack-sm text-sm text-secondary">
          <p>1. Your report receives a unique <span className="mono">FF-xxxx</span> tracking ID.</p>
          <p>2. Please drop the item at the Student Affairs Lost &amp; Found Desk or nearest security post.</p>
          <p>3. An officer confirms intake, assigns a storage slot, and publishes it for its owner to claim.</p>
        </div>
      </Card>
    );
  }

  return (
    <Card>
      <div className="row-nowrap" style={{ gap: 8 }}>
        <Sparkles size={18} style={{ color: "var(--hu-gold-600)" }} />
        <h3>Smart Inventory Check</h3>
      </div>
      {liveMatches.length === 0 ? (
        <p className="text-sm text-muted">
          Start entering a title, category, or campus location to check if your item has already been handed in.
        </p>
      ) : (
        <div className="stack-sm">
          <p className="text-xs text-muted">
            Found {liveMatches.length} possible match{liveMatches.length > 1 ? "es" : ""} already in desk custody:
          </p>
          {liveMatches.map(({ item, score, reasons }) => (
            <div
              key={item.id}
              style={{
                border: "1px solid var(--border-default)",
                borderRadius: "var(--radius-sm)",
                padding: 12,
                display: "grid",
                gap: 8,
                background: "var(--bg-canvas)",
              }}
            >
              <div className="row-nowrap">
                <ItemVisual item={item} size="sm" />
                <div className="flex-1" style={{ minWidth: 0 }}>
                  <strong className="truncate" style={{ display: "block", fontSize: 13 }}>
                    {item.title}
                  </strong>
                  <span className="text-xs text-muted">
                    {item.id} · {item.location}
                  </span>
                </div>
                <span className="match-chip">{score}%</span>
              </div>
              <div className="text-xs text-muted">{reasons.join(" · ")}</div>
              <Button size="sm" variant="secondary" onClick={() => onOpenItem(item)}>
                Inspect item
              </Button>
            </div>
          ))}
        </div>
      )}
    </Card>
  );
}
