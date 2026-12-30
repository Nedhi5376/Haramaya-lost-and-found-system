import { useMemo, useState } from "react";
import { LayoutGrid, List, Search } from "lucide-react";
import { Button, Card, EmptyState } from "@/components/ui";
import ItemCard from "@/components/items/ItemCard";
import { CATEGORIES, LOCATIONS } from "@/constants";
import { useDebounce } from "@/hooks";
import BrowseFilterBar from "./components/BrowseFilterBar";
import BrowseTableView from "./components/BrowseTableView";

export default function BrowseItems({ items, categories = CATEGORIES, locations = LOCATIONS, onOpenItem }) {
  const [query, setQuery] = useState("");
  const [category, setCategory] = useState("");
  const [location, setLocation] = useState("");
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");
  const [sortBy, setSortBy] = useState("newest");
  const [view, setView] = useState("grid");
  const [page, setPage] = useState(1);
  const pageSize = 12;
  const hasValidDateRange = !fromDate || !toDate || fromDate <= toDate;

  const debouncedQuery = useDebounce(query, 120);
  const activeQuery = query ? debouncedQuery : "";

  const filtered = useMemo(() => {
    const q = activeQuery.trim().toLowerCase();
    return items
      .filter((i) => i.status === "Available")
      .filter(() => hasValidDateRange)
      .filter((i) => !q || `${i.id} ${i.title} ${i.description} ${i.category} ${i.location}`.toLowerCase().includes(q))
      .filter((i) => !category || i.category === category)
      .filter((i) => !location || i.location === location)
      .filter((i) => !fromDate || i.date >= fromDate)
      .filter((i) => !toDate || i.date <= toDate)
      .sort((a, b) =>
        sortBy === "newest"
          ? b.date.localeCompare(a.date)
          : sortBy === "oldest"
          ? a.date.localeCompare(b.date)
          : a.title.localeCompare(b.title)
      );
  }, [items, activeQuery, category, location, fromDate, toDate, sortBy, hasValidDateRange]);

  const pageCount = Math.max(1, Math.ceil(filtered.length / pageSize));
  const currentPage = Math.min(page, pageCount);
  const visibleItems = filtered.slice((currentPage - 1) * pageSize, currentPage * pageSize);

  const hasFilters = Boolean(query || category || location || fromDate || toDate);
  const clearFilters = () => {
    setQuery("");
    setCategory("");
    setLocation("");
    setFromDate("");
    setToDate("");
    setPage(1);
  };

  return (
    <div className="stack-lg">
      <div className="page-header">
        <div className="page-header-copy">
          <h1>Browse found items</h1>
          <p>Search verified belongings currently held in custody at the Haramaya Lost &amp; Found Desk.</p>
        </div>
        <div className="segmented" role="group" aria-label="View mode">
          <button className={view === "grid" ? "active" : ""} onClick={() => setView("grid")}>
            <LayoutGrid size={15} /> Grid
          </button>
          <button className={view === "list" ? "active" : ""} onClick={() => setView("list")}>
            <List size={15} /> Table
          </button>
        </div>
      </div>

      <BrowseFilterBar
        query={query}
        onQueryChange={(val) => {
          setQuery(val);
          setPage(1);
        }}
        location={location}
        locations={locations}
        onLocationChange={(val) => {
          setLocation(val);
          setPage(1);
        }}
        fromDate={fromDate}
        onFromDateChange={(val) => {
          setFromDate(val);
          setPage(1);
        }}
        toDate={toDate}
        onToDateChange={(val) => {
          setToDate(val);
          setPage(1);
        }}
        sortBy={sortBy}
        onSortChange={(val) => {
          setSortBy(val);
          setPage(1);
        }}
        category={category}
        categories={categories}
        onCategoryChange={(val) => {
          setCategory(val);
          setPage(1);
        }}
        hasFilters={hasFilters}
        hasValidDateRange={hasValidDateRange}
        totalCount={filtered.length}
        onClear={clearFilters}
      />

      {filtered.length === 0 ? (
        <Card>
          <EmptyState
            icon={Search}
            title="No matching items found"
            description={
              hasValidDateRange
                ? "Try removing a filter or searching with a broader keyword. You can also file a lost report to get alerted when it turns up."
                : "Choose a start date on or before the end date."
            }
            action={
              hasFilters ? (
                <Button variant="secondary" onClick={clearFilters}>
                  Reset filters
                </Button>
              ) : null
            }
          />
        </Card>
      ) : view === "grid" ? (
        <div className="grid-cards">
          {visibleItems.map((item) => (
            <ItemCard key={item.id} item={item} onOpen={onOpenItem} />
          ))}
        </div>
      ) : (
        <BrowseTableView items={visibleItems} onOpenItem={onOpenItem} />
      )}

      {filtered.length > pageSize && (
        <div className="row-between">
          <span className="text-sm text-muted">
            Showing {(currentPage - 1) * pageSize + 1}–{Math.min(currentPage * pageSize, filtered.length)} of {filtered.length}
          </span>
          <div className="row">
            <Button variant="secondary" disabled={currentPage === 1} onClick={() => setPage(currentPage - 1)}>
              Previous
            </Button>
            <span className="text-sm text-muted" aria-live="polite">
              Page {currentPage} of {pageCount}
            </span>
            <Button variant="secondary" disabled={currentPage === pageCount} onClick={() => setPage(currentPage + 1)}>
              Next
            </Button>
          </div>
        </div>
      )}
    </div>
  );
}
