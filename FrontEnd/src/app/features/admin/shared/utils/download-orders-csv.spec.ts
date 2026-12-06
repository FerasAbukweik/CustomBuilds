import { formatCsvCell } from './download-orders-csv';

it('exports customer text literally and preserves numeric values', () => {
  expect(formatCsvCell('  =1+1')).toBe('"\'  =1+1"');
  expect(formatCsvCell('Ali, "Amman"')).toBe('"Ali, ""Amman"""');
  expect(formatCsvCell('+962700000000')).toBe('"\'+962700000000"');
  expect(formatCsvCell(-10)).toBe('"-10"');
  expect(formatCsvCell(undefined)).toBe('""');
});
