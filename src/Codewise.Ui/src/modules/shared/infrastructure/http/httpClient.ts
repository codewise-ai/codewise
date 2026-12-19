import axios, { type AxiosInstance } from "axios";

import {
  createApplicationError,
  toApplicationErrors,
  type ApplicationError,
} from "@/common/model/types/error";

/**
 * The only HTTP entry point of the UI. Feature adapters depend on this class;
 * nothing else may import axios or call fetch directly.
 */
export class HttpClient {
  private readonly instance: AxiosInstance;

  constructor(baseUrl: string) {
    this.instance = axios.create({
      baseURL: baseUrl,
      timeout: 20_000,
      headers: {
        "Content-Type": "application/json",
      },
    });
  }

  get<T>(url: string, params?: Record<string, unknown>): Promise<T> {
    return this.request<T>(() => this.instance.get<T>(url, { params }));
  }

  post<T>(url: string, body?: unknown): Promise<T> {
    return this.request<T>(() => this.instance.post<T>(url, body));
  }

  put<T>(url: string, body?: unknown): Promise<T> {
    return this.request<T>(() => this.instance.put<T>(url, body));
  }

  delete<T>(url: string): Promise<T> {
    return this.request<T>(() => this.instance.delete<T>(url));
  }

  private async request<T>(
    action: () => Promise<{ data: T }>,
  ): Promise<T> {
    try {
      const response = await action();
      return response.data;
    } catch (error) {
      throw normalizeHttpError(error);
    }
  }
}

function normalizeHttpError(error: unknown): ApplicationError[] {
  if (axios.isAxiosError(error)) {
    if (error.code === "ERR_NETWORK") {
      return [
        createApplicationError(
          "Connection failed",
          "The Codewise host is not reachable. Start it with `codewise run` and try again.",
        ),
      ];
    }

    const body = error.response?.data;

    if (typeof body === "string" && body.trim().length > 0) {
      return [createApplicationError("Request failed", body)];
    }

    if (body && typeof body === "object") {
      const record = body as Record<string, unknown>;

      if (typeof record.error === "string" && record.error.trim().length > 0) {
        const subject =
          typeof record.subject === "string" &&
          record.subject.toLowerCase() === "notfound"
            ? "Not found"
            : "Request failed";
        return [createApplicationError(subject, record.error)];
      }

      if (record.errors && typeof record.errors === "object") {
        const messages = Object.values(
          record.errors as Record<string, unknown>,
        )
          .flatMap((value) => (Array.isArray(value) ? value : [value]))
          .filter((value): value is string => typeof value === "string");

        if (messages.length > 0) {
          return messages.map((message) =>
            createApplicationError("Request failed", message),
          );
        }
      }

      if (typeof record.title === "string" && record.title.trim().length > 0) {
        return [createApplicationError("Request failed", record.title)];
      }

      if (typeof record.detail === "string" && record.detail.trim().length > 0) {
        return [createApplicationError("Request failed", record.detail)];
      }
    }

    const status = error.response?.status;
    if (status === 401 || status === 403) {
      return [
        createApplicationError(
          "Not authorized",
          "You are not allowed to access this resource.",
        ),
      ];
    }

    if (status === 404) {
      return [
        createApplicationError("Not found", "The requested resource was not found."),
      ];
    }

    if (status && status >= 500) {
      return [
        createApplicationError(
          "Server error",
          "The Codewise host reported an internal error.",
        ),
      ];
    }
  }

  return toApplicationErrors(error);
}
