import { Ban, Pencil } from "lucide-react";
import { Badge, Button, Drawer, Field, KeyValueList } from "@/components/ui";
import { formatDisplayDate } from "@/utils/date";

export default function ReportDetailDrawer({
  selectedReport,
  canModifySelected,
  editing,
  draft,
  setDraft,
  confirmCancel,
  error,
  today,
  categories,
  locations,
  onClose,
  onStartEditing,
  onStopEditing,
  onStartCancel,
  onStopCancel,
  onSubmitEdit,
  onConfirmCancel,
}) {
  const footer = editing ? (
    <>
      <Button variant="secondary" onClick={onStopEditing}>
        Back
      </Button>
      <Button type="submit" form="edit-report-form" variant="primary">
        Save changes
      </Button>
    </>
  ) : confirmCancel ? (
    <>
      <Button variant="secondary" onClick={onStopCancel}>
        Keep report
      </Button>
      <Button variant="danger" onClick={onConfirmCancel}>
        Confirm cancellation
      </Button>
    </>
  ) : canModifySelected ? (
    <>
      <Button variant="secondary" onClick={onStartEditing}>
        <Pencil size={15} /> Edit report
      </Button>
      <Button variant="danger" onClick={onStartCancel}>
        <Ban size={15} /> Cancel report
      </Button>
    </>
  ) : (
    <Button variant="secondary" onClick={onClose}>
      Close
    </Button>
  );

  return (
    <Drawer
      open={Boolean(selectedReport)}
      onClose={onClose}
      title={editing ? "Edit lost report" : selectedReport?.title || ""}
      subtitle={selectedReport ? `${selectedReport.type} report · ${selectedReport.id}` : ""}
      footer={footer}
    >
      {selectedReport && editing && draft ? (
        <form id="edit-report-form" className="stack-md" onSubmit={onSubmitEdit}>
          <Field
            label="Item title"
            required
            maxLength={100}
            value={draft.title}
            onChange={(e) => setDraft({ ...draft, title: e.target.value })}
          />
          <div className="form-grid">
            <Field
              label="Category"
              required
              options={
                draft.category && !categories.includes(draft.category)
                  ? [draft.category, ...categories]
                  : categories
              }
              value={draft.category}
              onChange={(e) => setDraft({ ...draft, category: e.target.value })}
            />
            <Field
              label="Date lost"
              required
              type="date"
              max={today}
              value={draft.date}
              onChange={(e) => setDraft({ ...draft, date: e.target.value })}
            />
          </div>
          <Field
            label="Campus location"
            required
            options={
              draft.location && !locations.includes(draft.location)
                ? [draft.location, ...locations]
                : locations
            }
            value={draft.location}
            onChange={(e) => setDraft({ ...draft, location: e.target.value })}
          />
          <Field
            label="Public description"
            as="textarea"
            required
            maxLength={1000}
            value={draft.description}
            onChange={(e) => setDraft({ ...draft, description: e.target.value })}
          />
          {error && (
            <span className="text-xs" role="alert" style={{ color: "var(--status-danger-fg)", fontWeight: 600 }}>
              {error}
            </span>
          )}
        </form>
      ) : selectedReport && confirmCancel ? (
        <div className="stack-md">
          <div className="callout warn">
            <Ban size={18} />
            <div className="text-sm">
              Cancel <strong>{selectedReport.title}</strong>? This report will be marked as cancelled and can no longer be edited.
            </div>
          </div>
          {error && (
            <span className="text-xs" role="alert" style={{ color: "var(--status-danger-fg)", fontWeight: 600 }}>
              {error}
            </span>
          )}
        </div>
      ) : selectedReport ? (
        <>
          <Badge status={selectedReport.status} />
          <KeyValueList
            rows={[
              ["Reference ID", <span className="mono">{selectedReport.id}</span>],
              ["Report type", selectedReport.type],
              ["Category", selectedReport.category],
              ["Location", selectedReport.location],
              ["Date filed", formatDisplayDate(selectedReport.date)],
              ["Public description", selectedReport.description],
              ["Private notes", selectedReport.privateNotes || "None provided"],
            ]}
          />
          {selectedReport.type === "Lost" && !canModifySelected && (
            <div className="callout warn">
              <Ban size={18} />
              <div className="text-sm">
                This report can no longer be changed because its status is <strong>{selectedReport.status}</strong>.
              </div>
            </div>
          )}
        </>
      ) : null}
    </Drawer>
  );
}
