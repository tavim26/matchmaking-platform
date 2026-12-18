import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../environments/environment';

const MIN_INTERVAL_MS = 10000;
let lastShownAt = 0;

export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const snackBar = inject(MatSnackBar);

  return next(request).pipe(
    catchError((error: HttpErrorResponse) => {
      const isApiCall = request.url.startsWith(environment.apiUrl);
      const isServerProblem = error.status === 0 || error.status >= 500;

      // Show at most one message every few seconds, so the polling does not flood the screen
      if (isApiCall && isServerProblem && Date.now() - lastShownAt > MIN_INTERVAL_MS) {
        lastShownAt = Date.now();
        const message =
          error.status === 0
            ? 'Cannot reach the server. Check your connection.'
            : 'The server had a problem. Please try again later.';
        snackBar.open(message, 'Close', { duration: 6000, panelClass: 'snack-error' });
      }

      return throwError(() => error);
    }),
  );
};