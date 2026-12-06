import { defer, finalize, map, tap, type Observable } from 'rxjs';
import { signal } from '@angular/core';
import { appendPage } from './append-page';
import { rollbackOnFailure } from './rollback-on-failure';

export class CatalogList<T extends { id: string }> {
  private readonly state = signal<T[]>([]);
  readonly rows = this.state.asReadonly();

  private readonly editing = new Set<string>();
  private changedDuringLoad?: Set<string>;

  load(request: Observable<T[]>, append = false) {
    return defer(() => {
      const changed = new Set(this.editing);
      this.changedDuringLoad = changed;

      return request.pipe(
        map((records) => {
          if (this.changedDuringLoad !== changed) return;

          const local = new Map(this.state().map((row) => [row.id, row]));
          const rows = new Map((append ? appendPage(this.state(), records) : records).map((row) => [row.id, row]));

          for (const id of changed) {
            const row = local.get(id);
            if (row) rows.set(id, row);
            else rows.delete(id);
          }

          this.state.set([...rows.values()]);
        }),
        finalize(() => {
          if (this.changedDuringLoad === changed) this.changedDuringLoad = undefined;
        }),
      );
    });
  }

  edit(draft: T) {
    if (this.editing.has(draft.id)) throw new Error('This item is already being saved.');

    const previous = this.state().find((row) => row.id === draft.id);
    this.editing.add(draft.id);
    this.replace(draft.id, draft);

    return (saved?: T) => {
      this.editing.delete(draft.id);
      this.replace(draft.id, saved ?? previous);
    };
  }

  private replace(id: string, next?: T) {
    this.changedDuringLoad?.add(id);
    if (next) this.changedDuringLoad?.add(next.id);

    this.state.update((rows) => {
      if (!next) return rows.filter((row) => row.id !== id);
      if (!rows.some((row) => row.id === id)) return [...rows, next];
      return rows.flatMap((row) => {
        if (row.id === id) return [next];
        return row.id === next.id ? [] : [row];
      });
    });
  }
}

export function saveCatalogChange<T extends { id: string }>(
  draft: T,
  request: Observable<T>,
  ...catalogs: CatalogList<T>[]
): Observable<T> {
  return defer(() => {
    const finish: Array<(saved?: T) => void> = [];
    const rollback = () => finish.forEach((update) => update());

    return defer(() => {
      for (const catalog of catalogs) finish.push(catalog.edit(draft));
      return request;
    }).pipe(
      tap((row) => finish.forEach((update) => update(row))),
      rollbackOnFailure(rollback),
    );
  });
}
