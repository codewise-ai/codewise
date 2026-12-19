/**
 * The single error shape used by the UI.
 *
 * Application boundaries (stores, pages) never see transport errors; the HTTP
 * client and the in-memory adapters normalize everything to this shape.
 */
export interface ApplicationError {
  subject: string;
  message: string;
  params?: Record<string, unknown>;
}

export function createApplicationError(
  subject: string,
  message: string,
  params?: Record<string, unknown>,
): ApplicationError {
  return { subject, message, params };
}

/** Normalizes any thrown value into the application error list. */
export function toApplicationErrors(error: unknown): ApplicationError[] {
  if (Array.isArray(error)) {
    const errors = error.filter(isApplicationError);
    if (errors.length > 0) {
      return errors;
    }
  }

  if (isApplicationError(error)) {
    return [error];
  }

  if (error instanceof Error) {
    return [createApplicationError("Request failed", error.message)];
  }

  if (typeof error === "string" && error.trim().length > 0) {
    return [createApplicationError("Request failed", error)];
  }

  return [createApplicationError("Request failed", "An unexpected error occurred.")];
}

function isApplicationError(value: unknown): value is ApplicationError {
  return (
    typeof value === "object" &&
    value !== null &&
    "subject" in value &&
    "message" in value &&
    typeof (value as ApplicationError).subject === "string" &&
    typeof (value as ApplicationError).message === "string"
  );
}
