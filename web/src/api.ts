// The one place the front end talks to the API.

/** The shape of the API's error bodies (RFC 9457 problem+json). */
export interface ProblemDetails {
    title?: string
    detail?: string
    status?: number
    /** Present on 400 validation errors: field name -> messages. */
    errors?: Record<string, string[]>
    traceId?: string
}

export class ApiError extends Error {
    readonly status: number
    readonly problem: ProblemDetails | null

    constructor(status: number, problem: ProblemDetails | null) {
        super(problem?.detail ?? problem?.title ?? `Request failed (${status})`)
        this.status = status
        this.problem = problem
    }
}

/**
 * Calls the API and returns the parsed JSON (or undefined for 204).
 * - The session lives in an HttpOnly cookie, so there is no token to manage here. The browser sends it.
 * - Every call carries X-Requested-With. The API refuses state-changing requests without it, which is one of its CSRF defences (a form on another site cannot set a custom header).
 * - Any non-2xx response becomes an ApiError, so callers can use try/catch instead of checking status codes.
 */
export async function api<T = void>(
    path: string,
    options: { method?: 'GET' | 'POST'; body?: unknown } = {},
): Promise<T> {
    const response = await fetch(path, {
        method: options.method ?? 'GET',
        credentials: 'same-origin',
        headers: {
            'X-Requested-With': 'ClinicSpace',
            ...(options.body !== undefined && { 'Content-Type': 'application/json' }),
        },
        body: options.body === undefined ? undefined : JSON.stringify(options.body),
    })

    if (!response.ok) {
        const problem = await response.json().catch(() => null)
        throw new ApiError(response.status, problem)
    }
    if (response.status === 204) return undefined as T
    return (await response.json()) as T
}