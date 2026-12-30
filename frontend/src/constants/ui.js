/**
 * Default seed reference lists and UI step definitions.
 */
export const CATEGORIES = [
  "Electronics",
  "ID & documents",
  "Keys",
  "Bags & accessories",
  "Personal items",
];

export const LOCATIONS = [
  "Central Library",
  "Main Gate",
  "Student Cafeteria",
  "ICT Building",
  "Engineering Block",
  "Administration Building",
  "Science Complex",
  "Sport Field",
];

export const STORAGE_SLOTS = [
  "Cabinet A · Tray 1",
  "Cabinet A · Tray 2",
  "Cabinet A · Tray 3",
  "Cabinet B · Shelf 1",
  "Cabinet B · Shelf 2",
  "Cabinet C · Locker 4",
  "Safe Vault · Drawer 1",
];

export const CLAIM_STEPS = [
  { key: "submitted", label: "Submitted", sub: "Claim filed" },
  { key: "review", label: "Under review", sub: "Officer check" },
  { key: "decision", label: "Decision", sub: "Approval / note" },
  { key: "pickup", label: "Pickup", sub: "Handover complete" },
];
