import { Clock3 } from "lucide-react";
import { Badge, Card, CardHeader, EmptyState } from "@/components/ui";

export default function UnclaimedAgingCard({ agingItems, ageBuckets, maxAgeBucket }) {
  return (
    <Card
      pad="lg"
      className="admin-chart-card"
      tabIndex={0}
      role="region"
      aria-label="Unclaimed item aging"
    >
      <CardHeader title="Unclaimed item aging" subtitle="Available items grouped by time in custody" />
      {agingItems.length > 0 ? (
        <div className="admin-aging-layout">
          <div className="admin-age-buckets">
            {ageBuckets.map((bucket) => (
              <div
                className="admin-age-bucket"
                key={bucket.key}
                tabIndex={0}
                role="img"
                aria-label={`${bucket.label}: ${bucket.count} unclaimed items`}
              >
                <div className="row-between text-sm">
                  <span>{bucket.label}</span>
                  <strong>{bucket.count}</strong>
                </div>
                <div className="progress-track">
                  <div
                    className={`progress-fill age-${bucket.key}`}
                    style={{ width: `${(bucket.count / maxAgeBucket) * 100}%` }}
                  />
                </div>
              </div>
            ))}
          </div>
          <div className="admin-aging-list">
            {agingItems.slice(0, 5).map((item) => (
              <div className="admin-aging-item" key={item.id}>
                <div className="admin-aging-copy">
                  <strong>{item.title}</strong>
                  <span className="text-xs text-muted">{item.location} · {item.storage || "Storage not assigned"}</span>
                </div>
                <Badge tone={item.ageInDays > 30 ? "warn" : "neutral"}>{item.ageInDays} days</Badge>
              </div>
            ))}
          </div>
        </div>
      ) : (
        <EmptyState icon={Clock3} title="No unclaimed items" description="Available items will appear here with their time in custody." />
      )}
    </Card>
  );
}
