import { Card, CardHeader, EmptyState } from "@/components/ui";

export default function LocationActivityCard({ locationCounts, maxLocationValue }) {
  return (
    <Card
      pad="lg"
      className="admin-chart-card"
      tabIndex={0}
      role="region"
      aria-label="Activity by location chart"
    >
      <CardHeader title="Activity by location" subtitle="Lost reports, verified finds, and returns" />
      {locationCounts.length > 0 ? (
        <>
          <div className="admin-location-legend">
            <span><i className="lost" /> Lost</span>
            <span><i className="found" /> Verified found</span>
            <span><i className="returned" /> Returned</span>
          </div>
          <div className="admin-location-list">
            {locationCounts.map((entry) => (
              <div className="admin-location-row" key={entry.location}>
                <div className="row-between text-sm">
                  <strong>{entry.location}</strong>
                  <span className="text-muted">{entry.lost + entry.found} records</span>
                </div>
                <div
                  className="admin-location-bars"
                  role="group"
                  aria-label={`${entry.location} activity`}
                >
                  {[
                    { key: "lost", label: "lost", count: entry.lost },
                    { key: "found", label: "verified found", count: entry.found },
                    { key: "returned", label: "returned", count: entry.returned },
                  ]
                    .filter((series) => series.count > 0)
                    .map((series) => (
                      <span
                        key={series.key}
                        className={series.key}
                        role="img"
                        tabIndex={0}
                        aria-label={`${entry.location}: ${series.count} ${series.label}`}
                        style={{ width: `${(series.count / maxLocationValue) * 100}%` }}
                        title={`${series.count} ${series.label}`}
                      />
                    ))}
                </div>
              </div>
            ))}
          </div>
        </>
      ) : (
        <EmptyState title="No location data yet" description="Location comparisons will appear as reports are recorded." />
      )}
    </Card>
  );
}
