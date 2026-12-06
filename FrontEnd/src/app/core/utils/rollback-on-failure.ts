import { defer, tap, type MonoTypeOperatorFunction } from 'rxjs';

export function rollbackOnFailure<T>(rollback: () => void): MonoTypeOperatorFunction<T> {
  return (source) =>
    defer(() => {
      let confirmed = false;
      const restore = () => {
        if (!confirmed) rollback();
      };

      return source.pipe(
        tap({
          next: () => {
            confirmed = true;
          },
          error: restore,
          complete: restore,
          unsubscribe: restore,
        }),
      );
    });
}
