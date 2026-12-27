import { HttpErrorResponse } from '@angular/common/http';

import { TEXTS } from '../constants/texts';

/** A failed API call, translated from Problem Details (RFC 9457). */
export interface ApiError {
  status: number;
  message: string;
  fieldErrors: Record<string, string[]>;
}

interface ProblemDetails {
  detail?: string;
  errors?: Record<string, string[]>;
}

export function toApiError({ status, error }: HttpErrorResponse): ApiError {
  const problem = (error ?? {}) as ProblemDetails;

  return {
    status,
    message: messageFor(status, problem),
    fieldErrors: problem.errors ?? {},
  };
}

function messageFor(status: number, problem: ProblemDetails): string {
  switch (status) {
    case 401:
      return TEXTS.errors.sessionExpired;
    case 403:
      return TEXTS.errors.forbidden;
    case 404:
      return TEXTS.errors.notFound;
    case 409:
      return problem.detail ?? TEXTS.errors.unexpected;
    case 429:
      return problem.detail ?? TEXTS.errors.tooManyAttempts;
    default:
      return TEXTS.errors.unexpected;
  }
}
