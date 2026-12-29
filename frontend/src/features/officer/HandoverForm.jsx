import { useState } from "react";
import { ArrowLeft, CheckCircle2, PackageCheck } from "lucide-react";
import { Badge, Button, Card, EmptyState, Field } from "@/components/ui";
import { useDisclosure } from "@/hooks";
import { getCurrentTimeHHMM, getTodayIsoDate } from "@/utils/date";
import HandoverQueueSidebar from "./components/HandoverQueueSidebar";
import HandoverConfirmModal from "./components/HandoverConfirmModal";

export default function HandoverForm({ claims, initialId, onCancel, onConfirm }) {
  const ready = claims.filter((c) => ["Approved", "Ready for pickup"].includes(c.status));
  const [selectedId, setSelectedId] = useState(
    ready.find((c) => c.id === initialId)?.id || ready[0]?.id || ""
  );
  const current = ready.find((c) => c.id === selectedId) || ready[0];

  const [date, setDate] = useState(getTodayIsoDate());
  const [time, setTime] = useState(getCurrentTimeHHMM());
  const [recipient, setRecipient] = useState(current?.claimantName || "");
  const [idDocumentType, setIdDocumentType] = useState("Campus ID");
  const [idDocumentNumber, setIdDocumentNumber] = useState("");
  const [verification, setVerification] = useState("University ID checked");
  const [note, setNote] = useState("Item handed over to approved claimant in good condition.");
  const confirmModal = useDisclosure(false);
  const [error, setError] = useState("");

  if (!current) {
    return (
      <div className="stack-lg">
        <h1>Record item return</h1>
        <Card>
          <EmptyState
            icon={CheckCircle2}
            title="No approved claims waiting for pickup"
            description="Approve an ownership claim first, then record the final ID-verified handover here."
            action={
              <Button variant="secondary" onClick={onCancel}>
                Back to desk overview
              </Button>
            }
          />
        </Card>
      </div>
    );
  }

  return (
    <div className="stack-lg">
      <div className="page-header">
        <div className="page-header-copy">
          <h1>Record item return</h1>
          <p>Verify the recipient’s university ID and generate an official handover receipt.</p>
        </div>
      </div>

      <div className="grid-asymmetric">
        <form
          className="card pad-lg"
          onSubmit={(e) => {
            e.preventDefault();
            setError("");
            confirmModal.open();
          }}
        >
          {error && (
            <div className="callout warn" role="alert">
              {error}
            </div>
          )}
          <div className="row-between">
            <div>
              <span className="mono text-xs text-muted">
                {current.id} · {current.itemId}
              </span>
              <h3>{current.itemTitle}</h3>
            </div>
            <Badge status={current.status} />
          </div>

          <div className="form-grid">
            <Field label="Handover date" type="date" required value={date} onChange={(e) => setDate(e.target.value)} />
            <Field label="Handover time" type="time" required value={time} onChange={(e) => setTime(e.target.value)} />
          </div>

          <div className="form-grid">
            <Field label="Recipient full name" required readOnly value={recipient} onChange={(e) => setRecipient(e.target.value)} />
            <Field
              label="Identity document type"
              required
              options={["Campus ID", "National ID", "Kebele ID", "Staff ID"]}
              value={idDocumentType}
              onChange={(e) => setIdDocumentType(e.target.value)}
            />
          </div>

          <div className="form-grid">
            <Field
              label="Identity document number"
              required
              maxLength={100}
              value={idDocumentNumber}
              onChange={(e) => setIdDocumentNumber(e.target.value)}
              placeholder="Enter the checked document number"
            />
            <Field
              label="Verification performed"
              required
              options={[
                "University ID checked",
                "National ID / Kebele ID checked",
                "Staff badge checked",
                "Student portal photo verified",
              ]}
              value={verification}
              onChange={(e) => setVerification(e.target.value)}
            />
          </div>

          <Field label="Notes" as="textarea" value={note} onChange={(e) => setNote(e.target.value)} />

          <div className="row" style={{ justifyContent: "flex-end" }}>
            <Button variant="secondary" onClick={onCancel}>
              <ArrowLeft size={15} /> Cancel
            </Button>
            <Button type="submit" variant="primary" size="lg">
              <PackageCheck size={16} /> Confirm return &amp; issue receipt
            </Button>
          </div>
        </form>

        <HandoverQueueSidebar
          ready={ready}
          current={current}
          onSelect={(c) => {
            setSelectedId(c.id);
            setRecipient(c.claimantName);
            setIdDocumentNumber("");
            setError("");
          }}
        />
      </div>

      <HandoverConfirmModal
        open={confirmModal.isOpen}
        current={current}
        recipient={recipient}
        onClose={confirmModal.close}
        onConfirm={() => {
          const result = onConfirm(current.id, {
            date,
            time,
            recipient,
            verification,
            idDocumentType,
            idDocumentNumber,
            notes: note,
          });
          confirmModal.close();
          if (result?.success === false) setError(result.message);
        }}
      />
    </div>
  );
}
