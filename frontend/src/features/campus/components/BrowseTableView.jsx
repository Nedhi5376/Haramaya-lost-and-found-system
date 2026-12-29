import { Badge, Card, Table } from "@/components/ui";
import ItemVisual from "@/components/items/ItemVisual";
import { formatDisplayDate } from "@/utils/date";

const TABLE_COLUMNS = [
  {
    key: "item",
    label: "Item",
    render: (it) => (
      <div className="row-nowrap">
        <ItemVisual item={it} size="sm" />
        <div className="stack-xs" style={{ gap: 1 }}>
          <span className="fw-600">{it.title}</span>
          <span className="text-xs text-muted">{it.category}</span>
        </div>
      </div>
    ),
  },
  { key: "id", label: "Ref", render: (it) => <span className="mono text-secondary">{it.id}</span> },
  { key: "location", label: "Found at" },
  { key: "date", label: "Date", render: (it) => formatDisplayDate(it.date) },
  { key: "status", label: "Status", render: (it) => <Badge status={it.status} /> },
];

export default function BrowseTableView({ items, onOpenItem }) {
  return (
    <Card pad="none">
      <Table columns={TABLE_COLUMNS} rows={items} onRowClick={onOpenItem} />
    </Card>
  );
}
