import { EMPTY, of, firstValueFrom, Subject } from 'rxjs';
import { CatalogList, saveCatalogChange } from './catalog-list';

describe('Catalog edits', () => {
  it('restores the first list if another list already has a pending edit', async () => {
    const first = new CatalogList<{ id: string }>();
    const second = new CatalogList<{ id: string }>();
    const row = { id: 'case' };
    const release = second.edit(row);

    await expect(firstValueFrom(saveCatalogChange(row, of(row), first, second))).rejects.toThrow(
      'already being saved',
    );

    expect(first.rows()).toEqual([]);
    expect(second.rows()).toEqual([row]);
    release();
    await firstValueFrom(saveCatalogChange(row, of(row), first, second));
    expect(first.rows()).toEqual([row]);
  });

  it('releases an optimistic edit when the request completes without confirming it', async () => {
    const catalog = new CatalogList<{ id: string }>();
    const row = { id: 'shell' };

    await firstValueFrom(saveCatalogChange(row, EMPTY, catalog), { defaultValue: undefined });

    expect(catalog.rows()).toEqual([]);
    await firstValueFrom(saveCatalogChange(row, of(row), catalog));
    expect(catalog.rows()).toEqual([row]);
  });

  it('rolls back only the rejected item when edits overlap a list read', async () => {
    const catalog = new CatalogList<{ id: string; price: number }>();
    const first = { id: 'a', price: 5 };
    const second = { id: 'b', price: 10 };
    await firstValueFrom(catalog.load(of([first, second])));

    const saveFirst = new Subject<typeof first>();
    const saveSecond = new Subject<typeof second>();
    const update = firstValueFrom(saveCatalogChange({ ...first, price: 6 }, saveFirst, catalog));
    const reload = firstValueFrom(catalog.load(of([first, second])));
    const other = firstValueFrom(saveCatalogChange({ ...second, price: 12 }, saveSecond, catalog));
    await reload;
    expect(catalog.rows().map((row) => row.price)).toEqual([6, 12]);

    saveSecond.next({ ...second, price: 12 });
    await other;
    saveFirst.error(new Error('Conflict'));
    await expect(update).rejects.toThrow('Conflict');
    expect(catalog.rows()).toEqual([first, { ...second, price: 12 }]);
  });

  it('replaces the local creation ID and removes a rejected creation', async () => {
    const catalog = new CatalogList<{ id: string }>();
    const accepted = new Subject<{ id: string }>();
    const created = firstValueFrom(saveCatalogChange({ id: 'local' }, accepted, catalog));
    accepted.next({ id: 'server' });
    await created;

    const rejected = new Subject<{ id: string }>();
    const creation = firstValueFrom(saveCatalogChange({ id: 'new' }, rejected, catalog));
    rejected.error(new Error('Rejected'));
    await expect(creation).rejects.toThrow('Rejected');
    expect(catalog.rows()).toEqual([{ id: 'server' }]);
  });
});
