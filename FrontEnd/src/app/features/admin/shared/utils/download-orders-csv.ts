export function downloadOrdersCsv(
  rows: ReadonlyArray<ReadonlyArray<string | number | undefined>>,
  filename: string,
): void {
  downloadCsv(rows, filename, ['Order ID', 'Customer', 'Status', 'Total JOD', 'Order date']);
}

export function downloadCsv(
  rows: ReadonlyArray<ReadonlyArray<string | number | undefined>>,
  filename: string,
  columns: readonly string[],
): void {
  const csv = [columns, ...rows].map((row) => row.map(formatCsvCell).join(',')).join('\r\n');

  const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }));
  const link = document.createElement('a');
  link.href = url;
  link.download = filename;
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

export function formatCsvCell(value: string | number | undefined): string {
  let text = String(value ?? '');

  // Spreadsheet apps can evaluate text fields as formulas even when the CSV field is quoted.
  if (typeof value === 'string' && (/^\s*[=+@-]/.test(text) || /^[\t\r\n]/.test(text))) {
    text = "'" + text;
  }

  return '"' + text.replaceAll('"', '""') + '"';
}
