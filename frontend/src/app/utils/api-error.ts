import { HttpErrorResponse } from '@angular/common/http';

export function getErrorMessages(error: HttpErrorResponse): string[] {
  if (error.status === 0) {
    return ['Cannot reach the server. Please try again later.'];
  }

  const body = error.error;
  if (body?.errors) {
    return Object.values(body.errors as Record<string, string[]>).flat();
  }
  if (body?.detail) {
    return [body.detail];
  }
  if (error.status === 429) {
    return ['Too many attempts. Please wait a minute and try again.'];
  }
  return ['Something went wrong. Please try again.'];
}