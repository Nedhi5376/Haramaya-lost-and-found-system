import { Button, Drawer, Field } from "@/components/ui";
import { getInitials } from "@/utils/id";

export default function EditUserDrawer({ editing, currentUserId, roles, onClose, onChange, onUpdateUser }) {
  return (
    <Drawer
      open={Boolean(editing)}
      onClose={onClose}
      title={editing?.name || "Edit account"}
      subtitle={editing ? `${editing.id} · ${editing.email}` : ""}
      footer={
        <Button variant="primary" onClick={onClose}>
          Done
        </Button>
      }
    >
      {editing && (
        <>
          <div className="row-nowrap" style={{ gap: 12 }}>
            <div className={`avatar lg ${editing.role === "System Administrator" ? "gold" : ""}`}>
              {getInitials(editing.name)}
            </div>
            <div>
              <strong>{editing.name}</strong>
              <div className="text-sm text-muted">{editing.department}</div>
            </div>
          </div>
          <Field
            label="Assigned role"
            options={roles}
            value={editing.role}
            disabled={editing.id === currentUserId}
            hint={editing.id === currentUserId ? "You cannot change your own active administrator role." : undefined}
            onChange={(e) => {
              if (!e.target.value || editing.id === currentUserId) return;
              onUpdateUser(editing.id, { role: e.target.value });
              onChange({ ...editing, role: e.target.value });
            }}
          />
          <Field
            label="Account status"
            options={["Active", "Inactive"]}
            value={editing.status}
            disabled={editing.id === currentUserId}
            hint={editing.id === currentUserId ? "You cannot deactivate your own active session." : undefined}
            onChange={(e) => {
              if (!e.target.value || editing.id === currentUserId) return;
              onUpdateUser(editing.id, { status: e.target.value });
              onChange({ ...editing, status: e.target.value });
            }}
          />
          <Field
            label="Department"
            value={editing.department}
            onChange={(e) => onChange({ ...editing, department: e.target.value })}
            onBlur={() => onUpdateUser(editing.id, { department: editing.department })}
          />
          <p className="text-xs text-muted">Changes apply immediately and are logged in the campus audit trail.</p>
        </>
      )}
    </Drawer>
  );
}
