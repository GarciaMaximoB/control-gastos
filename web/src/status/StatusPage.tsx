import { useQuery } from '@tanstack/react-query'
import { fetchHealth } from './health'

type Level = 'ok' | 'down' | 'unknown'

export function StatusPage() {
  const health = useQuery({
    queryKey: ['health'],
    // Query passes an AbortSignal: if the request is cancelled, fetch aborts and
    // the API's CancellationToken fires.
    queryFn: ({ signal }) => fetchHealth(signal),
    refetchInterval: 5_000,
    // A failed check is an answer, not something to retry: show it right away.
    retry: false,
  })

  // A network error (the dev server itself is gone) also means the API is unreachable.
  const status = health.isError ? { api: 'down' as const } : health.data

  const api: Level = !status ? 'unknown' : status.api === 'up' ? 'ok' : 'down'
  const database: Level =
    status?.api !== 'up' ? 'unknown' : status.database === 'reachable' ? 'ok' : 'down'

  return (
    <section className="space-y-4">
      <h1 className="text-2xl font-semibold">Estado del sistema</h1>
      <ul className="divide-y divide-slate-200 rounded-lg border border-slate-200 bg-white">
        <StatusRow label="API" level={api} />
        <StatusRow label="Base de datos" level={database} />
      </ul>
      <p className="text-sm text-slate-500">Se verifica cada 5 segundos.</p>
    </section>
  )
}

const levelStyles: Record<Level, { dot: string; text: string }> = {
  ok: { dot: 'bg-green-500', text: 'Funciona' },
  down: { dot: 'bg-red-500', text: 'Sin respuesta' },
  unknown: { dot: 'bg-slate-300', text: 'Sin datos' },
}

function StatusRow({ label, level }: { label: string; level: Level }) {
  const style = levelStyles[level]
  return (
    <li className="flex items-center justify-between p-4">
      <span className="font-medium">{label}</span>
      <span className="flex items-center gap-2">
        <span className={`size-3 rounded-full ${style.dot}`} aria-hidden="true" />
        {style.text}
      </span>
    </li>
  )
}
