import { Card, CardHeader, EmptyState } from "@/components/ui";

export default function StatusLifecycleCard({ statusDistribution, statusTotal }) {
  return (
    <Card
      pad="lg"
      className="admin-chart-card"
      tabIndex={0}
      role="region"
      aria-label="Found item lifecycle chart"
    >
      <CardHeader title="Found-item lifecycle" subtitle="Current status across all found-item reports" />
      {statusTotal > 0 ? (
        <>
          <div
            className="admin-status-stack"
            role="group"
            aria-label="Found item counts by status"
          >
            {statusDistribution.filter((status) => status.count > 0).map((status) => (
              <span
                key={status.key}
                className="admin-status-segment"
                role="img"
                tabIndex={0}
                aria-label={`${status.label}: ${status.count}`}
                style={{
                  width: `${(status.count / statusTotal) * 100}%`,
                  backgroundColor: status.color,
                }}
                title={`${status.label}: ${status.count}`}
              />
            ))}
          </div>
          <div className="admin-status-legend">
            {statusDistribution.map((status) => (
              <div className="admin-status-key" key={status.key}>
                <span className="admin-legend-dot" style={{ backgroundColor: status.color }} />
                <span>{status.label}</span>
                <strong>{status.count}</strong>
              </div>
            ))}
          </div>
        </>
      ) : (
        <EmptyState title="No found items yet" description="Item status totals will appear after reports are submitted." />
      )}
    </Card>
  );
}
