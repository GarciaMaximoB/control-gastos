import { useQuery } from '@tanstack/react-query'
import { fetchHealth } from './health'

type Level = 'checking' | 'ok' | 'down' | 'unknown'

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

  // Only the first check waits with nothing to show; later ones keep the last answer.
  const api: Level = health.isPending
    ? 'checking'
    : !status
      ? 'unknown'
      : status.api === 'up'
        ? 'ok'
        : 'down'
  const database: Level = health.isPending
    ? 'checking'
    : status?.api !== 'up'
      ? 'unknown'
      : status.database === 'reachable'
        ? 'ok'
        : 'down'

  return (
    <section>
      <h1 className="text-[2rem] leading-tight font-medium">Estado del sistema</h1>
      <ul className="mt-6 divide-y divide-niebla/40 border-y border-niebla/40">
        <StatusRow label="API" level={api} />
        <StatusRow label="Base de datos" level={database} />
      </ul>
      <p className="mt-4 text-[15px] text-niebla">Se verifica cada 5 segundos.</p>
    </section>
  )
}

const levelStyles: Record<Level, { dot: string; text: string }> = {
  checking: { dot: 'bg-niebla/40', text: 'Comprobando…' },
  ok: { dot: 'bg-hoja', text: 'Funciona' },
  down: { dot: 'bg-error', text: 'Sin respuesta' },
  unknown: { dot: 'bg-niebla/40', text: 'Sin datos' },
}

function StatusRow({ label, level }: { label: string; level: Level }) {
  const style = levelStyles[level]
  return (
    <li className="flex min-h-14 items-center justify-between gap-4 text-[17px]">
      <span className="font-medium">{label}</span>
      <span className="flex items-center gap-2 text-niebla">
        <span className={`size-2.5 rounded-full ${style.dot}`} aria-hidden="true" />
        {style.text}
      </span>
    </li>
  )
}
