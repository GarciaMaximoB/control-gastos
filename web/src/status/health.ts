type HealthResponse = {
  status: 'healthy' | 'unhealthy'
  database: 'reachable' | 'unreachable'
}

export type HealthStatus =
  | { api: 'up'; database: HealthResponse['database'] }
  | { api: 'down' }

/**
 * The API answers 200 when healthy and 503 with the same JSON body when the database is down.
 * Anything else (for example the dev proxy failing because the API is stopped) means the API is down.
 */
export async function fetchHealth(signal: AbortSignal): Promise<HealthStatus> {
  const response = await fetch('/api/health', { signal })

  const isJson = response.headers.get('content-type')?.includes('application/json') ?? false
  if ((response.status !== 200 && response.status !== 503) || !isJson) {
    return { api: 'down' }
  }

  const body = (await response.json()) as HealthResponse
  return { api: 'up', database: body.database }
}
