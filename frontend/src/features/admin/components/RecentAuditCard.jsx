import { ArrowRight } from "lucide-react";
import { Badge, Button, Card, CardHeader, Table } from "@/components/ui";

const AUDIT_COLUMNS = [
  { key: "id", label: "Event ID", render: (e) => <span className="mono text-secondary">{e.id}</span> },
  { key: "action", label: "Action", render: (e) => <span className="fw-600">{e.action}</span> },
  { key: "actor", label: "Actor" },
  { key: "timestamp", label: "Timestamp", render: (e) => <span className="text-muted text-sm">{e.timestamp}</span> },
  { key: "outcome", label: "Outcome", render: (e) => <Badge status={e.outcome} /> },
];

export default function RecentAuditCard({ audit, onViewAll }) {
  return (
    <Card pad="none">
      <CardHeader
        bordered
        title="Recent audit activity"
        subtitle="Latest recorded user, desk, and security events"
        action={
          <Button variant="ghost" size="sm" onClick={onViewAll}>
            View full log <ArrowRight size={14} />
          </Button>
        }
      />
      <Table columns={AUDIT_COLUMNS} rows={audit.slice(0, 5)} onRowClick={onViewAll} />
    </Card>
  );
}
