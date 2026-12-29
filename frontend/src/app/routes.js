import {
  LayoutDashboard,
  Search,
  AlertCircle,
  PackagePlus,
  FileText,
  ClipboardCheck,
  Inbox,
  GitCompare,
  UserCheck,
  PackageCheck,
  Users,
  History,
  Tags,
  BarChart3,
} from "lucide-react";

export function getRoleMenu(roleId, counts = {}) {
  if (roleId === "officer") {
    return [
      { id: "officer", label: "Desk Overview", icon: LayoutDashboard },
      { id: "intake", label: "Found-item Intake", icon: Inbox, count: counts.awaitingIntake },
      { id: "match", label: "Match Records", icon: GitCompare, count: counts.possibleMatches },
      { id: "review", label: "Review Claims", icon: UserCheck, count: counts.pendingClaims },
      { id: "handover", label: "Record Return", icon: PackageCheck, count: counts.readyPickup },
      { id: "summary", label: "Summary Reports", icon: BarChart3 },
    ];
  }
  if (roleId === "admin") {
    return [
      { id: "admin", label: "Admin Overview", icon: LayoutDashboard },
      { id: "users", label: "Manage Users", icon: Users, count: counts.userCount },
      { id: "reference", label: "Categories & Locations", icon: Tags },
      { id: "audit", label: "Audit Log", icon: History },
    ];
  }
  return [
    { id: "home", label: "Overview", icon: LayoutDashboard },
    { id: "browse", label: "Browse Found", icon: Search, count: counts.availableItems },
    { id: "lost", label: "Report Lost", icon: AlertCircle },
    { id: "found", label: "Report Found", icon: PackagePlus },
    { id: "reports", label: "My Reports", icon: FileText },
    { id: "claims", label: "My Claims", icon: ClipboardCheck, count: counts.openClaims },
  ];
}

export const PAGE_ROLE_MAP = {
  home: "campus",
  browse: "campus",
  details: "campus",
  claim: "campus",
  sent: "campus",
  lost: "campus",
  found: "campus",
  reports: "campus",
  claims: "campus",
  officer: "officer",
  intake: "officer",
  match: "officer",
  review: "officer",
  handover: "officer",
  returned: "officer",
  summary: "officer",
  admin: "admin",
  users: "admin",
  reference: "admin",
  audit: "admin",
};

export const PAGE_PATHS = {
  home: "/home",
  browse: "/browse",
  details: "/items/details",
  claim: "/items/claim",
  sent: "/claims/submitted",
  lost: "/report/lost",
  found: "/report/found",
  reports: "/my-reports",
  claims: "/my-claims",
  officer: "/officer",
  intake: "/officer/intake",
  match: "/officer/match",
  review: "/officer/review",
  handover: "/officer/handover",
  returned: "/officer/returned",
  summary: "/officer/summary",
  admin: "/admin",
  users: "/admin/users",
  reference: "/admin/reference",
  audit: "/admin/audit",
};

export function getPagePath(pageId, itemId) {
  if (pageId === "details" && itemId) return `/items/${encodeURIComponent(itemId)}`;
  if (pageId === "claim" && itemId) return `/items/${encodeURIComponent(itemId)}/claim`;
  return PAGE_PATHS[pageId] || "/home";
}

export function getPageFromPath(pathname) {
  const clean = pathname.replace(/\/+$/, "") || "/";
  if (/^\/items\/[^/]+\/claim$/.test(clean)) {
    const id = decodeURIComponent(clean.split("/")[2]);
    return { page: "claim", itemId: id };
  }
  if (/^\/items\/[^/]+$/.test(clean) && clean !== "/items/details" && clean !== "/items/claim") {
    const id = decodeURIComponent(clean.split("/")[2]);
    return { page: "details", itemId: id };
  }
  const match = Object.entries(PAGE_PATHS).find(([, path]) => path === clean);
  if (match) return { page: match[0], itemId: null };
  return { page: clean.slice(1) || "home", itemId: null };
}
