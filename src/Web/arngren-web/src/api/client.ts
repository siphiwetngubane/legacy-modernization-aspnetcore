/**
 * One thin HTTP client for the whole platform.
 *
 * Every call goes through the gateway, so the service name here maps to the
 * gateway's route prefix rather than to a host. The client attaches the bearer
 * token, generates a correlation ID so a request can be traced across services
 * in the server logs, and turns the API's RFC-7807 problem responses into a
 * typed error the UI can display.
 */

const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? '/gw';

export type ServiceName = 'identity' | 'catalog' | 'inventory' | 'orders';

export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  instance?: string;
  correlationId?: string;
  errors?: Record<string, string[]>;
}

export class ApiError extends Error {
  readonly status: number;
  readonly detail: string;
  readonly correlationId?: string;
  readonly fieldErrors?: Record<string, string[]>;

  constructor(status: number, title: string, detail: string, problem?: ProblemDetails) {
    super(title);
    this.name = 'ApiError';
    this.status = status;
    this.detail = detail;
    this.correlationId = problem?.correlationId;
    this.fieldErrors = problem?.errors;
  }

  /** Flattens ASP.NET model-validation errors into readable lines. */
  get validationLines(): string[] {
    if (!this.fieldErrors) return [];
    return Object.entries(this.fieldErrors).flatMap(([field, messages]) =>
      messages.map((message) => (field.startsWith('$') ? message : `${field}: ${message}`)),
    );
  }
}

/* The auth layer owns the token; the client only borrows it. */
let tokenReader: () => string | null = () => null;
let unauthorizedHandler: () => void = () => {};

export function configureAuth(reader: () => string | null, onUnauthorized: () => void): void {
  tokenReader = reader;
  unauthorizedHandler = onUnauthorized;
}

function correlationId(): string {
  // randomUUID needs a secure context; serving the built site over plain HTTP on
  // a LAN address would otherwise throw here.
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID().replace(/-/g, '');
  }
  return Array.from({ length: 32 }, () => Math.floor(Math.random() * 16).toString(16)).join('');
}

interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
  body?: unknown;
  query?: Record<string, string | number | boolean | undefined | null>;
  anonymous?: boolean;
  signal?: AbortSignal;
}

function buildUrl(service: ServiceName, path: string, query?: RequestOptions['query']): string {
  const url = `${BASE_URL}/${service}${path}`;
  if (!query) return url;

  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== undefined && value !== null && value !== '') {
      params.set(key, String(value));
    }
  }

  const qs = params.toString();
  return qs ? `${url}?${qs}` : url;
}

export async function request<T>(
  service: ServiceName,
  path: string,
  options: RequestOptions = {},
): Promise<T> {
  const { method = 'GET', body, query, anonymous = false, signal } = options;

  const headers: Record<string, string> = {
    Accept: 'application/json',
    'X-Correlation-Id': correlationId(),
  };

  if (body !== undefined) headers['Content-Type'] = 'application/json';

  const token = tokenReader();
  if (token && !anonymous) headers.Authorization = `Bearer ${token}`;

  let response: Response;
  try {
    response = await fetch(buildUrl(service, path, query), {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      signal,
    });
  } catch (error) {
    if ((error as Error).name === 'AbortError') throw error;
    throw new ApiError(
      0,
      'Cannot reach the platform',
      `The ${service} service did not respond. Check that the gateway is running on port 5000.`,
    );
  }

  if (response.status === 401 && !anonymous) {
    unauthorizedHandler();
    throw new ApiError(401, 'Session expired', 'Sign in again to continue.');
  }

  if (response.status === 429) {
    throw new ApiError(429, 'Too many requests', 'The rate limit was hit. Wait a moment and retry.');
  }

  if (response.status === 204) {
    return undefined as unknown as T;
  }

  const text = await response.text();
  const payload = text ? safeParse(text) : undefined;

  if (!response.ok) {
    const problem = (payload ?? {}) as ProblemDetails;
    throw new ApiError(
      response.status,
      problem.title ?? `Request failed (${response.status})`,
      problem.detail ?? 'The service returned an error without a description.',
      {
        ...problem,
        correlationId:
          problem.correlationId ?? response.headers.get('X-Correlation-Id') ?? undefined,
      },
    );
  }

  return payload as T;
}

function safeParse(text: string): unknown {
  try {
    return JSON.parse(text);
  } catch {
    return { detail: text };
  }
}

/** Liveness probe used by the status strip in the masthead. */
export async function pingGateway(): Promise<boolean> {
  try {
    const response = await fetch(`${BASE_URL}/health`, { method: 'GET' });
    return response.ok;
  } catch {
    return false;
  }
}
