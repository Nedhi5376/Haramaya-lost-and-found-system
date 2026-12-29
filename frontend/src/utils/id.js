/**
 * Generates the next sequential record ID using the given prefix.
 *
 * @param {string} prefix - Record prefix (e.g. "LF", "FF", "CL", "EV").
 * @param {string[]} [existingIds=[]] - Existing IDs to scan for the highest numeric suffix.
 * @param {number} [pad=4] - Minimum zero-padded width for the numeric suffix.
 * @returns {string} Next formatted identifier (e.g. "CL-0102").
 */
export function nextId(prefix, existingIds = [], pad = 4) {
  const maxNum = existingIds.reduce((max, id) => {
    const match = String(id).match(/(\d+)$/);
    return match ? Math.max(max, Number(match[1])) : max;
  }, 100);
  return `${prefix}-${String(maxNum + 1).padStart(pad, "0")}`;
}

/**
 * Extracts up to two uppercase initials from a user's full name.
 *
 * @param {string} [name=""] - Full name string.
 * @returns {string} One- or two-letter initials.
 */
export function getInitials(name = "") {
  return name
    .split(" ")
    .filter(Boolean)
    .slice(0, 2)
    .map((p) => p[0].toUpperCase())
    .join("");
}
