import { History, Users } from "lucide-react";
import { Button } from "@/components/ui";
import { CATEGORIES, LOCATIONS } from "@/constants";
import SummaryReports from "@/features/reports/SummaryReports";
import RecentAuditCard from "./components/RecentAuditCard";

export default function AdminOverview({
  audit = [],
  items = [],
  reports = [],
  monthlyStats = [],
  categories = CATEGORIES,
  locations = LOCATIONS,
  onNavigate,
}) {
  return (
    <SummaryReports
      title="Administration dashboard"
      subtitle="System health, inventory verification, recovery performance, location activity, and audit history."
      items={items}
      reports={reports}
      monthlyStats={monthlyStats}
      categories={categories}
      locations={locations}
      headerActions={
        <div className="row">
          <Button variant="secondary" onClick={() => onNavigate("audit")}>
            <History size={15} /> Audit log
          </Button>
          <Button variant="primary" onClick={() => onNavigate("users")}>
            <Users size={15} /> Manage users
          </Button>
        </div>
      }
      footer={<RecentAuditCard audit={audit} onViewAll={() => onNavigate("audit")} />}
    />
  );
}
