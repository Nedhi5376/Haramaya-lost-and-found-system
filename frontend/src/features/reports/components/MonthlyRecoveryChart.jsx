import { TrendingUp } from "lucide-react";
import { Card, CardHeader } from "@/components/ui";

export default function MonthlyRecoveryChart({ monthlyStats, maxVal, recoveryRate }) {
  return (
    <Card
      pad="lg"
      className="admin-chart-card"
      tabIndex={0}
      role="region"
      aria-label="Monthly recovery trend chart"
    >
      <CardHeader
        title="Monthly recovery trend"
        subtitle="Reported items vs verified returns across campus"
        action={
          <span className="badge badge-success">
            <TrendingUp size={12} /> {recoveryRate}% recovery rate
          </span>
        }
      />
      <div className="chart-bars" role="group" aria-label="Monthly reported and returned items">
        {monthlyStats.map((m) => (
          <div className="chart-col" key={m.month}>
            <div className="chart-pair">
              <div
                className="chart-bar"
                role="img"
                tabIndex={0}
                aria-label={`${m.month}: ${m.reported} items reported`}
                style={{ height: `${Math.round((m.reported / maxVal) * 100)}%` }}
                title={`${m.month}: ${m.reported} reported`}
              />
              <div
                className="chart-bar primary"
                role="img"
                tabIndex={0}
                aria-label={`${m.month}: ${m.returned} items returned`}
                style={{ height: `${Math.round((m.returned / maxVal) * 100)}%` }}
                title={`${m.month}: ${m.returned} returned`}
              />
            </div>
            <span className="chart-label">{m.month}</span>
          </div>
        ))}
      </div>
      <div className="row text-xs text-muted" style={{ gap: 16 }}>
        <span className="row-nowrap" style={{ gap: 6 }}>
          <span style={{ width: 10, height: 10, borderRadius: 3, background: "var(--hu-mint-200)", display: "inline-block" }} />
          Reported items
        </span>
        <span className="row-nowrap" style={{ gap: 6 }}>
          <span style={{ width: 10, height: 10, borderRadius: 3, background: "var(--hu-emerald-700)", display: "inline-block" }} />
          Returned to owner
        </span>
      </div>
    </Card>
  );
}
