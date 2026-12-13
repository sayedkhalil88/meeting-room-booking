import { HttpErrorResponse } from '@angular/common/http';
import { ApiErrorResponse } from '../models/booking.model';

export function extractApiErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return 'Unable to reach the server. Please make sure the backend API is running.';
    }

    const body = error.error as ApiErrorResponse | string | null | undefined;
    if (body && typeof body === 'object' && typeof body.message === 'string' && body.message.trim().length > 0) {
      return body.message;
    }

    if (typeof body === 'string' && body.trim().length > 0) {
      return body;
    }

    return `Request failed with status ${error.status}.`;
  }

  if (error instanceof Error && error.message) {
    return error.message;
  }

  return 'An unexpected error occurred. Please try again.';
}
