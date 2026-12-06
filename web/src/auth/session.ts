import { queryOptions } from '@tanstack/react-query'

export type Session = { username: string }

export const loginPath = '/entrar'

/**
 * A 401 from an endpoint that requires a session: the session expired or was revoked.
 * The query client reacts to it globally (see main.tsx), so no screen has to handle it.
 */
export class UnauthorizedError extends Error {
  constructor() {
    super('The session is missing or expired.')
    this.name = 'UnauthorizedError'
  }
}

/** For calls to endpoints that require a session: turns a 401 into an UnauthorizedError. */
export async function apiFetch(input: string, init?: RequestInit): Promise<Response> {
  const response = await fetch(input, init)
  if (response.status === 401) throw new UnauthorizedError()
  return response
}

export type LoginFailure = 'invalid' | 'tooManyAttempts' | 'unavailable'

/** Why a login attempt failed, so the screen can say something precise. */
export class LoginError extends Error {
  readonly reason: LoginFailure

  constructor(reason: LoginFailure) {
    super(`Login failed: ${reason}`)
    this.name = 'LoginError'
    this.reason = reason
  }
}

const isJson = (response: Response) =>
  response.headers.get('content-type')?.includes('application/json') ?? false

/**
 * JavaScript cannot read the HttpOnly cookie, so the only way to know whether there is a
 * session is to ask the API. A 401 here is an answer ("no session"), not an error, which is
 * why it returns null instead of throwing UnauthorizedError.
 */
export async function fetchSession(signal?: AbortSignal): Promise<Session | null> {
  const response = await fetch('/api/auth/me', { signal })
  if (response.status === 401) return null
  // Anything else, including an HTML page or a proxy error, means we could not find out.
  if (!response.ok || !isJson(response)) {
    throw new Error(`Session check failed with status ${response.status}`)
  }
  return (await response.json()) as Session
}

export async function login(username: string, password: string): Promise<Session> {
  let response: Response
  try {
    response = await fetch('/api/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ username, password }),
      // A request that never answers would leave "Entrando…" on screen forever.
      signal: AbortSignal.timeout(15_000),
    })
  } catch {
    throw new LoginError('unavailable')
  }

  // The API answers 401 for both an unknown user and a wrong password, on purpose.
  if (response.status === 401) throw new LoginError('invalid')
  if (response.status === 429) throw new LoginError('tooManyAttempts')
  if (!response.ok || !isJson(response)) throw new LoginError('unavailable')

  try {
    return (await response.json()) as Session
  } catch {
    throw new LoginError('unavailable')
  }
}

export async function logout(): Promise<void> {
  const response = await fetch('/api/auth/logout', { method: 'POST' })
  if (!response.ok) throw new Error(`Logout failed with status ${response.status}`)
}

export const sessionQueryKey = ['session'] as const

export const sessionQueryOptions = queryOptions({
  queryKey: sessionQueryKey,
  queryFn: ({ signal }) => fetchSession(signal),
  // The route guard asks on every navigation; a recent answer is good enough. An expired
  // session is still caught sooner, by the first API call that returns 401.
  staleTime: 5 * 60_000,
  // If the API is down, say so right away instead of leaving a blank screen during retries.
  retry: false,
})

/**
 * The redirect target arrives in the URL, so anyone can craft a link with it. Only paths of
 * this app are accepted: never another origin (`//evil.com`, `/\evil.com`), and never the
 * login screen itself, which would loop.
 */
export function safeRedirect(value: unknown): string {
  if (typeof value !== 'string' || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) {
    return '/'
  }

  let url: URL
  try {
    url = new URL(value, window.location.origin)
  } catch {
    return '/'
  }
  if (url.origin !== window.location.origin) return '/'

  const path = url.pathname.toLowerCase()
  if (path === loginPath || path.startsWith(`${loginPath}/`)) return '/'

  // Rebuilt from the parsed URL, so what we navigate to is exactly what was checked.
  return url.pathname + url.search + url.hash
}
