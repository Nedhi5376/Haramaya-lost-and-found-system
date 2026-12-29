import { useMemo } from "react";
import { useDebounce } from "./useDebounce";

/**
 * Computes strictly role-scoped quick-search results for CommandPalette.
 */
export function useCommandSearch({ query, roleId, activeUserId, menu, items, reports, claims, users, audit }) {
  const debouncedQuery = useDebounce(query, 120);
  const q = (query ? debouncedQuery : "").trim().toLowerCase();

  const filteredPages = useMemo(
    () => menu.filter((m) => !q || m.label.toLowerCase().includes(q)),
    [menu, q]
  );

  const filteredItems = useMemo(() => {
    if (roleId === "admin") return [];
    const visible =
      roleId === "officer" ? items : items.filter((i) => i.status === "Available");
    return visible
      .filter((i) => !q || `${i.id} ${i.title} ${i.category} ${i.location}`.toLowerCase().includes(q))
      .slice(0, 5);
  }, [roleId, items, q]);

  const filteredReports = useMemo(() => {
    if (!q || roleId !== "campus") return [];
    return reports
      .filter((r) => r.ownerId === activeUserId)
      .filter((r) => `${r.id} ${r.title} ${r.location}`.toLowerCase().includes(q))
      .slice(0, 3);
  }, [roleId, activeUserId, reports, q]);

  const filteredClaims = useMemo(() => {
    if (!q || roleId === "admin") return [];
    const visible = roleId === "officer" ? claims : claims.filter((c) => c.claimantId === activeUserId);
    return visible
      .filter((c) => `${c.id} ${c.itemTitle} ${c.claimantName}`.toLowerCase().includes(q))
      .slice(0, 3);
  }, [roleId, activeUserId, claims, q]);

  const filteredUsers = useMemo(() => {
    if (roleId !== "admin") return [];
    return users
      .filter((u) => !q || `${u.id} ${u.name} ${u.email} ${u.role}`.toLowerCase().includes(q))
      .slice(0, 4);
  }, [roleId, users, q]);

  const filteredAudit = useMemo(() => {
    if (!q || roleId !== "admin") return [];
    return audit
      .filter((a) => `${a.id} ${a.action} ${a.actor}`.toLowerCase().includes(q))
      .slice(0, 3);
  }, [roleId, audit, q]);

  const total =
    filteredPages.length +
    filteredItems.length +
    filteredReports.length +
    filteredClaims.length +
    filteredUsers.length +
    filteredAudit.length;

  return {
    filteredPages,
    filteredItems,
    filteredReports,
    filteredClaims,
    filteredUsers,
    filteredAudit,
    total,
  };
}
