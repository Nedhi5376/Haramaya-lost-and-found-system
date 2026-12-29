import { Upload, X } from "lucide-react";

export default function PhotoUploadField({ photo, photoError, onChange, onRemove }) {
  return (
    <div className="field">
      <span className="field-label">Photo (optional)</span>
      <label className="upload-zone">
        {photo ? (
          <img src={photo} alt="Preview" className="upload-preview" />
        ) : (
          <div className="upload-icon-box">
            <Upload size={20} />
          </div>
        )}
        <div className="flex-1">
          <strong style={{ fontSize: 13.5, display: "block" }}>
            {photo ? "Photo attached — click to replace" : "Click to upload an item photo"}
          </strong>
          <span className="text-xs text-muted">JPG or PNG up to 2 MB · Stored locally in demo</span>
        </div>
        {photo && (
          <button
            type="button"
            className="icon-btn"
            style={{ width: 30, height: 30 }}
            onClick={(e) => {
              e.preventDefault();
              onRemove();
            }}
            aria-label="Remove photo"
          >
            <X size={14} />
          </button>
        )}
        <input type="file" accept="image/jpeg,image/png" className="sr-only" onChange={onChange} />
      </label>
      {photoError && (
        <span className="text-xs" style={{ color: "var(--status-danger-fg)", fontWeight: 600 }}>
          {photoError}
        </span>
      )}
    </div>
  );
}
