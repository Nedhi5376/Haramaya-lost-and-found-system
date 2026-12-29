import { useMemo, useState } from "react";
import { Edit3, MapPin, Plus, Power, Search, Tags, Trash2 } from "lucide-react";
import { Badge, Button, Card, EmptyState, Field, Table } from "@/components/ui";
import { useDisclosure } from "@/hooks";
import ReferenceDataModal from "./components/ReferenceDataModal";

const TABS = [
  { id: "categories", label: "Categories", singular: "category", icon: Tags, placeholder: "e.g. Lab Equipment" },
  { id: "locations", label: "Campus Locations", singular: "location", icon: MapPin, placeholder: "e.g. Main Library" },
];

export default function ManageReferenceData({
  categories = [],
  locations = [],
  items = [],
  reports = [],
  onAddCategory,
  onUpdateCategory,
  onDeleteCategory,
  onAddLocation,
  onUpdateLocation,
  onDeleteLocation,
}) {
  const [activeTab, setActiveTab] = useState("categories");
  const [query, setQuery] = useState("");
  const [statusFilter, setStatusFilter] = useState("");
  const [error, setError] = useState("");

  const addModal = useDisclosure(false);
  const [newName, setNewName] = useState("");
  const [editing, setEditing] = useState(null);
  const [editName, setEditName] = useState("");
  const [editActive, setEditActive] = useState(true);
  const [modalError, setModalError] = useState("");

  const isCategory = activeTab === "categories";
  const tabMeta = TABS.find((t) => t.id === activeTab);
  const entries = isCategory ? categories : locations;
  const nameLabel = `${isCategory ? "Category" : "Location"} name`;
  const maxLength = isCategory ? 100 : 120;

  const usageCountMap = useMemo(() => {
    const counts = new Map();
    const bump = (name) => {
      if (!name) return;
      counts.set(name, (counts.get(name) || 0) + 1);
    };
    items.forEach((it) => bump(isCategory ? it.category : it.location));
    reports.forEach((rep) => bump(isCategory ? rep.category : rep.location));
    return counts;
  }, [items, reports, isCategory]);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    return entries
      .filter((entry) => !q || `${entry.id} ${entry.name}`.toLowerCase().includes(q))
      .filter(
        (entry) =>
          !statusFilter ||
          (statusFilter === "Active" ? entry.isActive : !entry.isActive)
      );
  }, [entries, query, statusFilter]);

  const activeCount = entries.filter((e) => e.isActive).length;
  const inactiveCount = entries.length - activeCount;

  const switchTab = (tabId) => {
    setActiveTab(tabId);
    setQuery("");
    setStatusFilter("");
    setError("");
    setModalError("");
  };

  const handleCreate = (e) => {
    e.preventDefault();
    const handler = isCategory ? onAddCategory : onAddLocation;
    const res = handler(newName);
    if (res?.success === false) {
      setModalError(res.message);
      return;
    }
    setNewName("");
    setModalError("");
    addModal.close();
  };

  const openEdit = (entry) => {
    setEditing(entry);
    setEditName(entry.name);
    setEditActive(entry.isActive);
    setModalError("");
    setError("");
  };

  const handleUpdate = (e) => {
    e.preventDefault();
    if (!editing) return;
    const handler = isCategory ? onUpdateCategory : onUpdateLocation;
    const res = handler(editing.id, { name: editName, isActive: editActive });
    if (res?.success === false) {
      setModalError(res.message);
      return;
    }
    setEditing(null);
    setModalError("");
  };

  const handleToggleActive = (entry) => {
    setError("");
    const handler = isCategory ? onUpdateCategory : onUpdateLocation;
    const res = handler(entry.id, { name: entry.name, isActive: !entry.isActive });
    if (res?.success === false) setError(res.message);
  };

  const handleDelete = (entry) => {
    setError("");
    const handler = isCategory ? onDeleteCategory : onDeleteLocation;
    const res = handler(entry.id);
    if (res?.success === false) setError(res.message);
  };

  const columns = [
    {
      key: "id",
      label: "ID",
      render: (entry) => <span className="mono text-secondary">{entry.id}</span>,
    },
    {
      key: "name",
      label: nameLabel,
      render: (entry) => <span className="fw-600">{entry.name}</span>,
    },
    {
      key: "usage",
      label: "Records using",
      render: (entry) => {
        const count = usageCountMap.get(entry.name) || 0;
        return (
          <span className="text-sm text-muted">
            {count} record{count !== 1 ? "s" : ""}
          </span>
        );
      },
    },
    {
      key: "status",
      label: "Status",
      render: (entry) => <Badge status={entry.isActive ? "Active" : "Inactive"} />,
    },
    {
      key: "actions",
      label: "",
      align: "right",
      render: (entry) => (
        <div className="row-nowrap" style={{ justifyContent: "flex-end", gap: 6 }}>
          <Button
            size="sm"
            variant="ghost"
            onClick={(e) => {
              e.stopPropagation();
              openEdit(entry);
            }}
          >
            <Edit3 size={14} /> Edit
          </Button>
          <Button
            size="sm"
            variant="ghost"
            onClick={(e) => {
              e.stopPropagation();
              handleToggleActive(entry);
            }}
          >
            <Power size={14} /> {entry.isActive ? "Deactivate" : "Activate"}
          </Button>
          <Button
            size="sm"
            variant="ghost"
            onClick={(e) => {
              e.stopPropagation();
              handleDelete(entry);
            }}
            style={{ color: "var(--status-danger-fg)" }}
          >
            <Trash2 size={14} /> Delete
          </Button>
        </div>
      ),
    },
  ];

  return (
    <div className="stack-lg">
      <div className="page-header">
        <div className="page-header-copy">
          <h1>Categories &amp; locations</h1>
          <p>
            Manage reference data used across lost and found reporting. Entries already in use cannot be deleted — deactivate them instead.
          </p>
        </div>
        <Button
          variant="primary"
          onClick={() => {
            setNewName("");
            setModalError("");
            setError("");
            addModal.open();
          }}
        >
          <Plus size={15} /> Add {tabMeta.singular}
        </Button>
      </div>

      <div className="row-between">
        <div className="segmented" role="tablist" aria-label="Reference data type">
          {TABS.map((tab) => {
            const Icon = tab.icon;
            const list = tab.id === "categories" ? categories : locations;
            return (
              <button
                key={tab.id}
                role="tab"
                aria-selected={activeTab === tab.id}
                className={activeTab === tab.id ? "active" : ""}
                onClick={() => switchTab(tab.id)}
              >
                <Icon size={15} /> {tab.label} ({list.length})
              </button>
            );
          })}
        </div>
        <div className="row" style={{ gap: 8 }}>
          <Badge tone="success">{activeCount} Active</Badge>
          {inactiveCount > 0 && <Badge tone="neutral">{inactiveCount} Inactive</Badge>}
        </div>
      </div>

      {error && (
        <div className="callout warn" role="alert">
          {error}
        </div>
      )}

      <Card pad="none">
        <div style={{ padding: "14px 18px", borderBottom: "1px solid var(--border-default)" }}>
          <div className="filter-bar">
            <Field
              label={`Search ${tabMeta.label.toLowerCase()}`}
              icon={Search}
              placeholder="Search by name or ID..."
              value={query}
              onChange={(e) => setQuery(e.target.value)}
            />
            <Field
              label="Status"
              options={["Active", "Inactive"]}
              placeholder="All statuses"
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
            />
          </div>
        </div>
        {filtered.length === 0 ? (
          <div style={{ padding: 24 }}>
            <EmptyState
              icon={tabMeta.icon}
              title={`No matching ${tabMeta.label.toLowerCase()}`}
              description="Try clearing your filters or add a new entry."
            />
          </div>
        ) : (
          <Table columns={columns} rows={filtered} onRowClick={openEdit} />
        )}
      </Card>

      <ReferenceDataModal
        open={addModal.isOpen}
        mode="add"
        title={`Add ${tabMeta.singular}`}
        formId="add-ref-form"
        submitLabel={`Create ${tabMeta.singular}`}
        nameLabel={nameLabel}
        maxLength={maxLength}
        placeholder={tabMeta.placeholder}
        nameValue={newName}
        onNameChange={(e) => {
          setNewName(e.target.value);
          if (modalError) setModalError("");
        }}
        error={modalError}
        onClose={() => {
          addModal.close();
          setModalError("");
        }}
        onSubmit={handleCreate}
      />

      <ReferenceDataModal
        open={Boolean(editing)}
        mode="edit"
        title={editing ? `Edit ${tabMeta.singular} · ${editing.id}` : ""}
        formId="edit-ref-form"
        submitLabel="Save changes"
        nameLabel={nameLabel}
        maxLength={maxLength}
        nameValue={editName}
        onNameChange={(e) => {
          setEditName(e.target.value);
          if (modalError) setModalError("");
        }}
        statusValue={editActive}
        onStatusChange={setEditActive}
        error={modalError}
        onClose={() => {
          setEditing(null);
          setModalError("");
        }}
        onSubmit={handleUpdate}
      />
    </div>
  );
}
