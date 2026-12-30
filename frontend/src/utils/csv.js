/**
 * Escapes tabular data into RFC 4180 CSV and triggers a browser file download.
 *
 * @param {string} filename - Output filename ending in `.csv`.
 * @param {string[]} headers - Column header labels.
 * @param {Array<Array<unknown>>} rows - Row value arrays aligned with `headers`.
 */
export function exportToCsv(filename, headers, rows) {
  const esc = (val) => {
    const s = String(val ?? "");
    return /[",\n]/.test(s) ? `"${s.replace(/"/g, '""')}"` : s;
  };
  const csv = [headers.map(esc).join(","), ...rows.map((r) => r.map(esc).join(","))].join("\n");
  const blob = new Blob([csv], { type: "text/csv;charset=utf-8;" });
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = filename;
  link.click();
  URL.revokeObjectURL(url);
}
