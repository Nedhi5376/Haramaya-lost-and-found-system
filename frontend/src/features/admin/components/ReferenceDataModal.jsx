import { Button, Field, Modal } from "@/components/ui";

export default function ReferenceDataModal({
  open,
  mode,
  title,
  formId,
  submitLabel,
  nameLabel,
  maxLength,
  placeholder,
  nameValue,
  onNameChange,
  statusValue,
  onStatusChange,
  error,
  onClose,
  onSubmit,
}) {
  return (
    <Modal
      open={open}
      onClose={onClose}
      title={title}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Cancel
          </Button>
          <Button variant="primary" type="submit" form={formId}>
            {submitLabel}
          </Button>
        </>
      }
    >
      <form id={formId} className="stack-md" onSubmit={onSubmit}>
        {error && (
          <div className="callout warn" role="alert">
            {error}
          </div>
        )}
        <Field
          label={nameLabel}
          required
          maxLength={maxLength}
          placeholder={placeholder}
          value={nameValue}
          onChange={onNameChange}
        />
        {mode === "edit" && (
          <Field
            label="Status"
            options={[
              { value: "Active", label: "Active (available in report forms)" },
              { value: "Inactive", label: "Inactive (hidden from new reports)" },
            ]}
            value={statusValue ? "Active" : "Inactive"}
            onChange={(e) => onStatusChange(e.target.value === "Active")}
          />
        )}
      </form>
    </Modal>
  );
}
