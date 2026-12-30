/**
 * Computes a weighted similarity score (0–99) between a lost report and a found item.
 * Weights: category (+35), location (+25), keyword overlap (up to +30), date proximity (+5/+10).
 *
 * @param {object} lost - Lost report or draft form payload.
 * @param {object} found - Found inventory item.
 * @returns {{ score: number, reasons: string[] }} Similarity percentage and human-readable reasons.
 */
export function computeMatchScore(lost, found) {
  if (!lost || !found) return { score: 0, reasons: [] };
  let score = 0;
  const reasons = [];

  if (lost.category && found.category && lost.category === found.category) {
    score += 35;
    reasons.push("Same category");
  }
  if (lost.location && found.location && lost.location === found.location) {
    score += 25;
    reasons.push("Same campus location");
  }

  const stop = new Set(["the", "and", "with", "for", "near", "from", "black", "blue", "small", "item"]);
  const words = (text = "") =>
    text
      .toLowerCase()
      .replace(/[^a-z0-9\s]/g, " ")
      .split(/\s+/)
      .filter((w) => w.length >= 3 && !stop.has(w));

  const lostWords = new Set(words(`${lost.title} ${lost.description || ""} ${lost.privateNotes || ""}`));
  const foundWords = words(`${found.title} ${found.description || ""} ${found.privateNotes || ""}`);
  const overlap = [...new Set(foundWords.filter((w) => lostWords.has(w)))];

  if (overlap.length > 0) {
    score += Math.min(30, overlap.length * 10);
    reasons.push(`Matching keywords: ${overlap.slice(0, 3).join(", ")}`);
  }

  if (lost.date && found.date) {
    const t1 = Date.parse(lost.date);
    const t2 = Date.parse(found.date);
    if (!Number.isNaN(t1) && !Number.isNaN(t2)) {
      const days = Math.abs(Math.round((t2 - t1) / 86400000));
      if (days <= 2) {
        score += 10;
        reasons.push("Reported within 2 days");
      } else if (days <= 7) {
        score += 5;
        reasons.push("Reported within 1 week");
      }
    }
  }

  return { score: Math.min(99, score), reasons };
}
