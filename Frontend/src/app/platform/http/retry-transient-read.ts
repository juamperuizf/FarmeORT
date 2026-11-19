import { HttpErrorResponse } from '@angular/common/http';
import { MonoTypeOperatorFunction, retry, throwError, timer } from 'rxjs';

const transientStatuses = new Set([0, 502, 503, 504]);

export function retryTransientRead<T>(): MonoTypeOperatorFunction<T> {
  return retry<T>({
    count: 3,
    delay: (error: unknown) =>
      error instanceof HttpErrorResponse && transientStatuses.has(error.status)
        ? timer(1000)
        : throwError(() => error),
  });
}
