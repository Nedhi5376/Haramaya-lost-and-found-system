import { Search, SlidersHorizontal, X } from "lucide-react";
import { Button, Card, Field } from "@/components/ui";

export default function BrowseFilterBar({
  query,
  onQueryChange,
  location,
  locations,
  onLocationChange,
  fromDate,
  onFromDateChange,
  toDate,
  onToDateChange,
  sortBy,
  onSortChange,
  category,
  categories,
  onCategoryChange,
  hasFilters,
  hasValidDateRange,
  totalCount,
  onClear,
}) {
  return (
    <Card>
      <div className="filter-bar">
        <Field
          label="Search catalog"
          icon={Search}
          placeholder="Item name, keyword, or reference (e.g. FF-1088)"
          value={query}
          onChange={(e) => onQueryChange(e.target.value)}
        />
        <Field
          label="Campus location"
          options={locations}
          placeholder="All locations"
          value={location}
          onChange={(e) => onLocationChange(e.target.value)}
        />
        <Field
          label="Found from"
          type="date"
          value={fromDate}
          max={toDate || undefined}
          onChange={(e) => onFromDateChange(e.target.value)}
        />
        <Field
          label="Found to"
          type="date"
          value={toDate}
          min={fromDate || undefined}
          onChange={(e) => onToDateChange(e.target.value)}
        />
        <Field
          label="Sort by"
          options={[
            { value: "newest", label: "Newest first" },
            { value: "oldest", label: "Oldest first" },
            { value: "title", label: "Name (A–Z)" },
          ]}
          value={sortBy}
          onChange={(e) => {
            if (e.target.value) onSortChange(e.target.value);
          }}
        />
        <Button variant="secondary" disabled={!hasFilters} onClick={onClear} style={{ height: 40 }}>
          <X size={15} /> Clear
        </Button>
      </div>
      {!hasValidDateRange && (
        <div className="text-xs" role="alert" style={{ color: "var(--status-danger-fg)", fontWeight: 600, marginTop: 8 }}>
          The start date must be on or before the end date.
        </div>
      )}

      <div className="divider" />

      <div className="row-between">
        <div className="chip-row">
          <button className={`chip ${!category ? "active" : ""}`} onClick={() => onCategoryChange("")}>
            <SlidersHorizontal size={12} /> All categories
          </button>
          {categories.map((cat) => (
            <button
              key={cat}
              className={`chip ${category === cat ? "active" : ""}`}
              onClick={() => onCategoryChange(category === cat ? "" : cat)}
            >
              {cat}
            </button>
          ))}
        </div>
        <span className="text-sm text-muted fw-600">
          {totalCount} found item{totalCount !== 1 ? "s" : ""}
        </span>
      </div>
    </Card>
  );
}
