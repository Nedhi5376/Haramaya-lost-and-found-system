import { useMemo, useState } from "react";
import {
  CheckCircle2,
  ClipboardCheck,
  FileText,
  PackageCheck,
  TrendingUp,
  X,
} from "lucide-react";
import { Button, Card, Field, StatCard } from "@/components/ui";
import { CATEGORIES, LOCATIONS } from "@/constants";
import MonthlyRecoveryChart from "./components/MonthlyRecoveryChart";
import CategoryBreakdownCard from "./components/CategoryBreakdownCard";
import StatusLifecycleCard from "./components/StatusLifecycleCard";
import LocationActivityCard from "./components/LocationActivityCard";
import UnclaimedAgingCard from "./components/UnclaimedAgingCard";

const VERIFIED_ITEM_STATUSES = ["Available", "Claimed", "Ready for pickup", "Returned"];

function getAgeInDays(date) {
  const foundAt = new Date(`${date}T00:00:00`);
  if (Number.isNaN(foundAt.getTime())) return null;
  return Math.max(0, Math.floor((Date.now() - foundAt.getTime()) / 86400000));
}

/**
 * Shared US-14 Summary Reports view used by both Lost & Found Officers
 * and System Administrators (via AdminOverview).
 */
export default function SummaryReports({
  title = "Summary reports",
  subtitle = "Operational summary of lost reports, verified found items, recovery rate, and unclaimed aging.",
  headerActions = null,
  footer = null,
  items = [],
  reports = [],
  monthlyStats = [],
  categories = CATEGORIES,
  locations = LOCATIONS,
}) {
  const [startDate, setStartDate] = useState("");
  const [endDate, setEndDate] = useState("");
  const hasDateFilter = Boolean(startDate || endDate);
  const hasValidDateRange = !startDate || !endDate || startDate <= endDate;

  const filteredItems = useMemo(() => {
    if (!hasValidDateRange) return [];
    return items
      .filter((item) => !startDate || (item.date && item.date >= startDate))
      .filter((item) => !endDate || (item.date && item.date <= endDate));
  }, [items, startDate, endDate, hasValidDateRange]);

  const filteredReports = useMemo(() => {
    if (!hasValidDateRange) return [];
    return reports
      .filter((report) => !startDate || (report.date && report.date >= startDate))
      .filter((report) => !endDate || (report.date && report.date <= endDate));
  }, [reports, startDate, endDate, hasValidDateRange]);

  const maxVal = Math.max(...monthlyStats.map((m) => m.reported), 1);
  const totalReportedInPeriod = monthlyStats.reduce((sum, month) => sum + month.reported, 0);
  const totalReturnedInPeriod = monthlyStats.reduce((sum, month) => sum + month.returned, 0);
  const pendingVerification = filteredItems.filter((item) =>
    ["Pending Verification", "Awaiting intake"].includes(item.status)
  ).length;
  const verifiedItems = filteredItems.filter((item) => VERIFIED_ITEM_STATUSES.includes(item.status));
  const returnedItems = filteredItems.filter((item) => item.status === "Returned").length;
  const recoveryRate = hasDateFilter
    ? verifiedItems.length
      ? Math.round((returnedItems / verifiedItems.length) * 100)
      : 0
    : totalReportedInPeriod
    ? Math.round((totalReturnedInPeriod / totalReportedInPeriod) * 100)
    : 0;

  const categoryCounts = categories
    .map((cat) => ({
      cat,
      count: filteredItems.filter((i) => i.category === cat).length,
    }))
    .sort((a, b) => b.count - a.count);
  const maxCat = Math.max(...categoryCounts.map((c) => c.count), 1);

  const statusDistribution = [
    {
      key: "pending",
      label: "Pending verification",
      count: pendingVerification,
      color: "var(--status-warn-dot)",
    },
    {
      key: "available",
      label: "Available",
      count: filteredItems.filter((item) => item.status === "Available").length,
      color: "var(--status-success-dot)",
    },
    {
      key: "claimed",
      label: "Claimed / pickup",
      count: filteredItems.filter((item) => ["Claimed", "Ready for pickup"].includes(item.status)).length,
      color: "var(--status-info-dot)",
    },
    {
      key: "returned",
      label: "Returned",
      count: returnedItems,
      color: "var(--hu-forest-900)",
    },
    {
      key: "rejected",
      label: "Rejected",
      count: filteredItems.filter((item) => item.status === "Rejected").length,
      color: "var(--status-danger-dot)",
    },
  ];
  const statusTotal = statusDistribution.reduce((sum, status) => sum + status.count, 0);

  const locationCounts = locations
    .map((location) => ({
      location,
      lost: filteredReports.filter((report) => report.type === "Lost" && report.location === location).length,
      found: verifiedItems.filter((item) => item.location === location).length,
      returned: filteredItems.filter((item) => item.location === location && item.status === "Returned").length,
    }))
    .filter((entry) => entry.lost + entry.found > 0)
    .sort((a, b) => b.lost + b.found - (a.lost + a.found));
  const maxLocationValue = Math.max(
    ...locationCounts.flatMap((entry) => [entry.lost, entry.found, entry.returned]),
    1
  );

  const agingItems = filteredItems
    .filter((item) => item.status === "Available" && item.date)
    .map((item) => ({ ...item, ageInDays: getAgeInDays(item.date) }))
    .filter((item) => item.ageInDays !== null)
    .sort((a, b) => b.ageInDays - a.ageInDays);
  const ageBuckets = [
    { key: "week", label: "0–7 days", count: agingItems.filter((item) => item.ageInDays <= 7).length },
    {
      key: "month",
      label: "8–30 days",
      count: agingItems.filter((item) => item.ageInDays > 7 && item.ageInDays <= 30).length,
    },
    { key: "older", label: "31+ days", count: agingItems.filter((item) => item.ageInDays > 30).length },
  ];
  const maxAgeBucket = Math.max(...ageBuckets.map((bucket) => bucket.count), 1);

  return (
    <div className="stack-lg admin-dashboard">
      <div className="page-header">
        <div className="page-header-copy">
          <h1>{title}</h1>
          <p>{subtitle}</p>
        </div>
        {headerActions}
      </div>

      <Card>
        <div className="filter-bar">
          <Field
            label="Start date"
            type="date"
            value={startDate}
            max={endDate || undefined}
            onChange={(e) => setStartDate(e.target.value)}
          />
          <Field
            label="End date"
            type="date"
            value={endDate}
            min={startDate || undefined}
            onChange={(e) => setEndDate(e.target.value)}
          />
          <Button
            variant="secondary"
            disabled={!hasDateFilter}
            onClick={() => {
              setStartDate("");
              setEndDate("");
            }}
            style={{ height: 40 }}
          >
            <X size={15} /> Clear dates
          </Button>
        </div>
        {!hasValidDateRange && (
          <div className="callout warn" role="alert" style={{ marginTop: 10 }}>
            Start date must be on or before end date.
          </div>
        )}
      </Card>

      <div className="grid-stats admin-stats">
        <StatCard
          label="Total reports"
          value={filteredReports.length}
          hint={hasDateFilter ? "In selected date range" : "Lost and found submissions"}
          icon={FileText}
          tone="emerald"
        />
        <StatCard label="Verified found" value={verifiedItems.length} hint="Items cleared for custody" icon={PackageCheck} tone="info" />
        <StatCard label="Items returned" value={returnedItems} hint="Successfully handed over" icon={CheckCircle2} tone="success" />
        <StatCard
          label="Recovery rate"
          value={`${recoveryRate}%`}
          hint={hasDateFilter ? "Returned / verified found" : "Across recorded months"}
          icon={TrendingUp}
          tone="gold"
        />
        <StatCard label="Awaiting verification" value={pendingVerification} hint="Officer intake queue" icon={ClipboardCheck} tone="gold" />
      </div>

      <div className="grid-asymmetric">
        <MonthlyRecoveryChart monthlyStats={monthlyStats} maxVal={maxVal} recoveryRate={recoveryRate} />
        <CategoryBreakdownCard categoryCounts={categoryCounts} maxCat={maxCat} />
      </div>

      <div className="admin-insights-grid">
        <StatusLifecycleCard statusDistribution={statusDistribution} statusTotal={statusTotal} />
        <LocationActivityCard locationCounts={locationCounts} maxLocationValue={maxLocationValue} />
      </div>

      <UnclaimedAgingCard agingItems={agingItems} ageBuckets={ageBuckets} maxAgeBucket={maxAgeBucket} />

      {footer}
    </div>
  );
}
