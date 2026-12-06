import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, Subject, defer, finalize, of, share, switchMap, takeUntil, tap } from 'rxjs';

type Resource = 'accessories' | 'designs' | 'parts' | 'cart' | 'orders' | 'addresses' | 'notifications';
type Params = Record<string, string | number | boolean>;

const lifetime = 5 * 60_000;
const maxEntriesPerResource = 100;

class ReadGroup {
  readonly entries = new Map<string, Observable<unknown>>();
  readonly version = Symbol();
  readonly expiresAt = Date.now() + lifetime;
}

@Injectable({ providedIn: 'root' })
export class PageReadCache {
  private readonly groups = new Map<Resource, ReadGroup>();

  private readonly cancelSession = new Subject<void>();
  private readonly sessionId = signal(0);
  readonly session = this.sessionId.asReadonly();

  generation(resource: Resource): symbol {
    return this.group(resource).version;
  }

  private group(resource: Resource): ReadGroup {
    let group = this.groups.get(resource);
    if (!group || Date.now() >= group.expiresAt) {
      group = new ReadGroup();
      this.groups.set(resource, group);
    }
    return group;
  }

  read<T>(resource: Resource, key: string, source: Observable<T>): Observable<T> {
    return defer(() => {
      const group = this.group(resource);
      const entries = group.entries;
      const cached = entries.get(key);
      if (cached) return cached as Observable<T>;

      // Store the result before notifying subscribers, including firstValueFrom.
      const request: Observable<T> = source.pipe(
        // A write can finish while this GET is in flight. Deliver the current read to both callers.
        switchMap((value) => this.groups.get(resource) === group ? of(value) : this.read(resource, key, source)),
        takeUntil(this.cancelSession),
        tap((value) => {
          if (entries.get(key) === request) entries.set(key, of(value));
        }),
        finalize(() => {
          if (entries.get(key) === request) entries.delete(key);
        }),
        share(),
      );

      if (entries.size >= maxEntriesPerResource) entries.delete(entries.keys().next().value!);
      entries.set(key, request);
      return request;
    });
  }

  invalidate(...resources: Resource[]): void {
    for (const resource of resources) this.groups.delete(resource);
  }

  clear(): void {
    this.groups.clear();
    this.sessionId.update((value) => value + 1);
    this.cancelSession.next();
  }
}

// Only page-data APIs opt in. Authentication and writes always reach the server.
export function injectCachedGet(resource: Resource) {
  const cache = inject(PageReadCache);
  const http = inject(HttpClient);

  return <T>(url: string, { params = {} }: { params?: Params } = {}) => {
    const sorted = Object.entries(params).sort(([a], [b]) => a.localeCompare(b));
    const query = new HttpParams({ fromObject: Object.fromEntries(sorted) });
    return cache.read(resource, url + '?' + query.toString(), http.get<T>(url, { params: query }));
  };
}
