import { useMemo, useState } from "react";
import { Edit3, Search, UserPlus } from "lucide-react";
import { Badge, Button, Card, Field, Table } from "@/components/ui";
import { useDisclosure } from "@/hooks";
import { getInitials } from "@/utils/id";
import EditUserDrawer from "./components/EditUserDrawer";
import AddUserModal from "./components/AddUserModal";

const ROLES = ["Campus User", "Lost & Found Officer", "System Administrator"];
const EMPTY_USER = { name: "", email: "", department: "", role: "Campus User", status: "Active" };

export default function ManageUsers({ currentUserId, users, onAddUser, onUpdateUser }) {
  const [query, setQuery] = useState("");
  const [roleFilter, setRoleFilter] = useState("");
  const [statusFilter, setStatusFilter] = useState("");
  const [editing, setEditing] = useState(null);
  const addModal = useDisclosure(false);
  const [newUser, setNewUser] = useState(EMPTY_USER);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    return users
      .filter((u) => !q || `${u.name} ${u.id} ${u.email} ${u.department}`.toLowerCase().includes(q))
      .filter((u) => !roleFilter || u.role === roleFilter)
      .filter((u) => !statusFilter || u.status === statusFilter);
  }, [users, query, roleFilter, statusFilter]);

  const columns = [
    {
      key: "name",
      label: "User",
      render: (u) => (
        <div className="row-nowrap">
          <div className={`avatar ${u.role === "System Administrator" ? "gold" : ""}`}>{getInitials(u.name)}</div>
          <div className="stack-xs" style={{ gap: 1 }}>
            <span className="fw-600">{u.name}</span>
            <span className="text-xs text-muted">{u.email}</span>
          </div>
        </div>
      ),
    },
    { key: "id", label: "Account ID", render: (u) => <span className="mono text-secondary">{u.id}</span> },
    { key: "department", label: "Department" },
    {
      key: "role",
      label: "Role",
      render: (u) => (
        <Badge tone={u.role === "System Administrator" ? "info" : u.role === "Lost & Found Officer" ? "warn" : "neutral"}>
          {u.role}
        </Badge>
      ),
    },
    { key: "lastActive", label: "Last active", render: (u) => <span className="text-sm text-muted">{u.lastActive}</span> },
    { key: "status", label: "Status", render: (u) => <Badge status={u.status} /> },
    {
      key: "edit",
      label: "",
      align: "right",
      render: (u) => (
        <Button
          size="sm"
          variant="ghost"
          onClick={(e) => {
            e.stopPropagation();
            setEditing(u);
          }}
        >
          <Edit3 size={14} /> Edit
        </Button>
      ),
    },
  ];

  const handleCreate = (e) => {
    e.preventDefault();
    onAddUser(newUser);
    setNewUser(EMPTY_USER);
    addModal.close();
  };

  return (
    <div className="stack-lg">
      <div className="page-header">
        <div className="page-header-copy">
          <h1>Manage users</h1>
          <p>Assign workspace roles, activate accounts, and maintain campus directory access.</p>
        </div>
        <Button variant="primary" onClick={addModal.open}>
          <UserPlus size={15} /> Add user account
        </Button>
      </div>

      <Card>
        <div className="filter-bar">
          <Field icon={Search} label="Search" placeholder="Name, ID, email, or department" value={query} onChange={(e) => setQuery(e.target.value)} />
          <Field label="Role" options={ROLES} placeholder="All roles" value={roleFilter} onChange={(e) => setRoleFilter(e.target.value)} />
          <Field label="Status" options={["Active", "Inactive"]} placeholder="All statuses" value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)} />
          <Button
            variant="secondary"
            style={{ height: 40 }}
            onClick={() => {
              setQuery("");
              setRoleFilter("");
              setStatusFilter("");
            }}
          >
            Clear
          </Button>
        </div>
      </Card>

      <Card pad="none">
        <Table columns={columns} rows={filtered} onRowClick={(u) => setEditing(u)} />
      </Card>

      <EditUserDrawer
        editing={editing}
        currentUserId={currentUserId}
        roles={ROLES}
        onClose={() => setEditing(null)}
        onChange={setEditing}
        onUpdateUser={onUpdateUser}
      />

      <AddUserModal
        open={addModal.isOpen}
        roles={ROLES}
        newUser={newUser}
        onChange={setNewUser}
        onClose={addModal.close}
        onSubmit={handleCreate}
      />
    </div>
  );
}
