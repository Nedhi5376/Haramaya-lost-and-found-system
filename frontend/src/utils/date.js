/**
 * Formats an ISO date string (`YYYY-MM-DD`) into a readable `DD MMM YYYY` label.
 *
 * @param {string} dateStr - Raw date string or ISO date.
 * @returns {string} Display date or `"—"` when empty.
 */
export function formatDisplayDate(dateStr) {
  if (!dateStr) return "—";
  if (/^\d{4}-\d{2}-\d{2}$/.test(dateStr)) {
    const d = new Date(`${dateStr}T00:00:00`);
    return d.toLocaleDateString("en-GB", { day: "2-digit", month: "short", year: "numeric" });
  }
  return dateStr;
}

/**
 * Returns today's date in `YYYY-MM-DD` format for date inputs and records.
 *
 * @returns {string} ISO date string.
 */
export function getTodayIsoDate() {
  return new Date().toISOString().slice(0, 10);
}

/**
 * Returns the current local time in `HH:MM` (24-hour) format.
 *
 * @returns {string} Time string.
 */
export function getCurrentTimeHHMM() {
  return new Date().toTimeString().slice(0, 5);
}

/**
 * Returns the current date and time formatted for audit log timestamps.
 *
 * @returns {string} Timestamp such as `"23 Dec 2026, 16:12"`.
 */
export function formatNowTimestamp() {
  const now = new Date();
  const date = now.toLocaleDateString("en-GB", { day: "2-digit", month: "short", year: "numeric" });
  const time = now.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit", hour12: false });
  return `${date}, ${time}`;
}
