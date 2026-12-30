/**
 * Exact Role strings aligned 1:1 with docs/api-contract.md
 * and backend/src/LostAndFound.Api/Helpers/AppConstants.cs.
 */
export const CONTRACT_ROLES = {
  CAMPUS_USER: "Campus User",
  OFFICER: "Lost & Found Officer",
  ADMIN: "System Administrator",
};

export const ROLE_ID_MAP = {
  [CONTRACT_ROLES.CAMPUS_USER]: 1,
  [CONTRACT_ROLES.OFFICER]: 2,
  [CONTRACT_ROLES.ADMIN]: 3,
};

export const DEMO_USER_IDS = ["U-0149", "U-0007", "U-0002", "U-0153", "U-0011", "U-0164"];
export const QUICK_DEMO_USER_IDS = ["U-0149", "U-0007", "U-0002"];

export const ROLE_META = {
  campus: {
    id: "campus",
    label: "Campus User",
    shortLabel: "Campus",
    defaultPage: "home",
    defaultUserId: "U-0149",
    description: "Report lost or found items & track claims",
  },
  officer: {
    id: "officer",
    label: "Lost & Found Officer",
    shortLabel: "Officer",
    defaultPage: "officer",
    defaultUserId: "U-0007",
    description: "Intake items, link matches & verify returns",
  },
  admin: {
    id: "admin",
    label: "System Administrator",
    shortLabel: "Admin",
    defaultPage: "admin",
    defaultUserId: "U-0002",
    description: "Manage campus accounts, reference data & audit logs",
  },
};
