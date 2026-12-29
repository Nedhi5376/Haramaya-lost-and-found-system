import { ShieldAlert } from "lucide-react";
import { Button, Modal } from "@/components/ui";

export default function HandoverConfirmModal({ open, current, recipient, onClose, onConfirm }) {
  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Confirm item handover?"
      subtitle="This action completes the claim and writes an immutable entry to the audit log."
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Go back
          </Button>
          <Button variant="primary" onClick={onConfirm}>
            Complete return
          </Button>
        </>
      }
    >
      <div className="callout warn">
        <ShieldAlert size={18} />
        <div className="text-sm">
          Confirming marks <strong className="mono">{current.itemId}</strong> and claim{" "}
          <strong className="mono">{current.id}</strong> as <strong>Returned</strong> to{" "}
          <strong>{recipient}</strong>.
        </div>
      </div>
    </Modal>
  );
}
