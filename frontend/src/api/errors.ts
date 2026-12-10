import { isAxiosError } from 'axios';
import type { ProblemDetails } from '@/types/api';

export interface ApiError {
  status: number | null;
  message: string;
  /** Field errors keyed by camelCase field name. */
  fieldErrors: Record<string, string>;
  traceId?: string;
}

const camel = (key: string) => (key ? key[0]!.toLowerCase() + key.slice(1) : key);

/** Normalizes anything thrown by axios into a UI-friendly error built from ProblemDetails. */
export function toApiError(error: unknown): ApiError {
  if (isAxiosError<ProblemDetails>(error)) {
    if (!error.response) {
      return { status: null, message: 'Cannot reach the server. Check your connection and try again.', fieldErrors: {} };
    }
    const problem = error.response.data ?? {};
    const fieldErrors: Record<string, string> = {};
    for (const [key, messages] of Object.entries(problem.errors ?? {})) {
      if (messages[0]) fieldErrors[camel(key)] = messages[0];
    }
    return {
      status: error.response.status,
      message: problem.detail ?? problem.title ?? `Request failed (${error.response.status}).`,
      fieldErrors,
      traceId: problem.traceId,
    };
  }
  return { status: null, message: error instanceof Error ? error.message : 'Something went wrong.', fieldErrors: {} };
}
