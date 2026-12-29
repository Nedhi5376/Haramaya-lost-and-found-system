import { Button, Field, Modal } from "@/components/ui";

export default function AddUserModal({ open, roles, newUser, onChange, onClose, onSubmit }) {
  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Add campus account"
      subtitle="Provision a new student, staff, officer, or administrator account."
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Cancel
          </Button>
          <Button variant="primary" type="submit" form="add-user-form">
            Create account
          </Button>
        </>
      }
    >
      <form id="add-user-form" className="stack-md" onSubmit={onSubmit}>
        <Field
          label="Full name"
          required
          placeholder="e.g. Mekdes Alemu"
          value={newUser.name}
          onChange={(e) => onChange({ ...newUser, name: e.target.value })}
        />
        <Field
          label="University email"
          type="email"
          required
          placeholder="name@haramaya.edu.et"
          value={newUser.email}
          onChange={(e) => onChange({ ...newUser, email: e.target.value })}
        />
        <Field
          label="Department / unit"
          placeholder="e.g. Software Engineering"
          value={newUser.department}
          onChange={(e) => onChange({ ...newUser, department: e.target.value })}
        />
        <div className="form-grid">
          <Field
            label="Role"
            options={roles}
            required
            value={newUser.role}
            onChange={(e) => onChange({ ...newUser, role: e.target.value })}
          />
          <Field
            label="Status"
            options={["Active", "Inactive"]}
            required
            value={newUser.status}
            onChange={(e) => onChange({ ...newUser, status: e.target.value })}
          />
        </div>
      </form>
    </Modal>
  );
}
