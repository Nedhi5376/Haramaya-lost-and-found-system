import { Card, CardHeader } from "@/components/ui";

export default function CategoryBreakdownCard({ categoryCounts, maxCat }) {
  return (
    <Card
      pad="lg"
      className="admin-chart-card"
      tabIndex={0}
      role="region"
      aria-label="Inventory by category chart"
    >
      <CardHeader title="Inventory by category" subtitle="Current desk holdings" />
      <div className="stack-md">
        {categoryCounts.map(({ cat, count }) => (
          <div className="stack-xs" key={cat} style={{ gap: 5 }}>
            <div className="row-between text-sm">
              <span className="fw-600">{cat}</span>
              <span className="mono text-muted">{count}</span>
            </div>
            <div className="progress-track">
              <div className="progress-fill" style={{ width: `${Math.round((count / maxCat) * 100)}%` }} />
            </div>
          </div>
        ))}
      </div>
    </Card>
  );
}
