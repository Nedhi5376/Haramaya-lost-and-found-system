import { useMemo, useState } from "react";
import { ArrowLeft } from "lucide-react";
import { Button, Field } from "@/components/ui";
import { ALLOWED_PHOTO_TYPES, CATEGORIES, LOCATIONS, MAX_PHOTO_BYTES } from "@/constants";
import { getTodayIsoDate } from "@/utils/date";
import { computeMatchScore } from "@/utils/matching";
import PhotoUploadField from "./components/PhotoUploadField";
import LiveMatchPanel from "./components/LiveMatchPanel";

export default function ReportForm({
  kind = "lost",
  items,
  categories = CATEGORIES,
  locations = LOCATIONS,
  onCancel,
  onSubmit,
  onOpenItem,
}) {
  const isLost = kind === "lost";
  const today = getTodayIsoDate();
  const [title, setTitle] = useState("");
  const [category, setCategory] = useState("");
  const [date, setDate] = useState(today);
  const [location, setLocation] = useState("");
  const [description, setDescription] = useState("");
  const [privateNotes, setPrivateNotes] = useState("");
  const [photo, setPhoto] = useState(null);
  const [photoError, setPhotoError] = useState("");
  const [formError, setFormError] = useState("");

  const liveMatches = useMemo(() => {
    if (!isLost || (!title && !category && !location)) return [];
    const draft = { title, category, location, date, description, privateNotes };
    return items
      .filter((it) => it.status === "Available")
      .map((it) => ({ item: it, ...computeMatchScore(draft, it) }))
      .filter((m) => m.score >= 35)
      .sort((a, b) => b.score - a.score)
      .slice(0, 3);
  }, [isLost, title, category, location, date, description, privateNotes, items]);

  const handlePhoto = (e) => {
    setPhotoError("");
    const file = e.target.files?.[0];
    if (!file) return;
    if (!ALLOWED_PHOTO_TYPES.includes(file.type)) {
      setPhoto(null);
      setPhotoError("Only JPG and PNG images are allowed.");
      return;
    }
    if (file.size > MAX_PHOTO_BYTES) {
      setPhoto(null);
      setPhotoError("Photo must be 2 MB or smaller (per API contract).");
      return;
    }
    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === "string") {
        setPhoto(reader.result);
      } else {
        setPhotoError("The selected photo could not be read.");
      }
    };
    reader.onerror = () => {
      setPhoto(null);
      setPhotoError("The selected photo could not be read.");
    };
    reader.readAsDataURL(file);
  };

  const handleSubmit = (e) => {
    e.preventDefault();
    const result = onSubmit({
      type: isLost ? "Lost" : "Found",
      title,
      category,
      date,
      location,
      description,
      privateNotes,
      photo,
    });
    if (result?.success === false) {
      setFormError(result.message);
      return;
    }
    setFormError("");
  };

  return (
    <div className="stack-lg">
      <div className="page-header">
        <div className="page-header-copy">
          <h1>Report a {kind} item</h1>
          <p>
            {isLost
              ? "Tell us what went missing. Our smart matcher checks currently held items as you type."
              : "Log an item you found on campus so the officer can receive it into custody and notify its owner."}
          </p>
        </div>
      </div>

      <div className="grid-asymmetric">
        <form className="card pad-lg" onSubmit={handleSubmit}>
          {formError && (
            <div className="callout warn" role="alert">
              {formError}
            </div>
          )}
          <Field
            label="Item title"
            required
            maxLength={100}
            placeholder={isLost ? "e.g. Black HP laptop charger" : "e.g. Silver Casio wristwatch"}
            value={title}
            onChange={(e) => {
              setTitle(e.target.value);
              setFormError("");
            }}
          />

          <div className="form-grid">
            <Field label="Category" required options={categories} value={category} onChange={(e) => setCategory(e.target.value)} />
            <Field
              label={`Date ${kind}`}
              required
              type="date"
              max={today}
              value={date}
              onChange={(e) => {
                setDate(e.target.value);
                setFormError("");
              }}
            />
          </div>

          <Field
            label="Campus location"
            required
            options={locations}
            placeholder="Where was it last seen / found?"
            value={location}
            onChange={(e) => setLocation(e.target.value)}
          />

          <Field
            label="Public description"
            as="textarea"
            required
            maxLength={1000}
            placeholder="Color, size, brand, or visible condition shown on the catalog."
            value={description}
            onChange={(e) => {
              setDescription(e.target.value);
              setFormError("");
            }}
          />

          <Field
            label="Private identifying details"
            as="textarea"
            placeholder="Unique scratches, stickers, lock-screen wallpaper, or contents inside..."
            hint="Kept private — used only for officer verification and match checks."
            value={privateNotes}
            onChange={(e) => setPrivateNotes(e.target.value)}
          />

          <PhotoUploadField
            photo={photo}
            photoError={photoError}
            onChange={handlePhoto}
            onRemove={() => {
              setPhoto(null);
              setPhotoError("");
            }}
          />

          <div className="row" style={{ justifyContent: "flex-end", marginTop: 6 }}>
            <Button variant="secondary" onClick={onCancel}>
              <ArrowLeft size={15} /> Cancel
            </Button>
            <Button type="submit" variant={isLost ? "primary" : "gold"} size="lg">
              Submit {kind} report
            </Button>
          </div>
        </form>

        <div className="stack-md">
          <LiveMatchPanel isLost={isLost} liveMatches={liveMatches} onOpenItem={onOpenItem} />
        </div>
      </div>
    </div>
  );
}
