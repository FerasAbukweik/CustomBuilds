export function appendPage<T extends { id: string }>(current: T[], page: T[]): T[] {
  const seen = new Set(current.map((item) => item.id));
  const rows = [...current];

  for (const item of page) {
    if (seen.has(item.id)) continue;

    seen.add(item.id);
    rows.push(item);
  }

  return rows;
}
