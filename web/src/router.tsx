import { useQueryClient, type QueryClient } from '@tanstack/react-query'
import {
  createRootRouteWithContext,
  createRoute,
  createRouter,
  Link,
  Outlet,
  redirect,
  useRouter,
} from '@tanstack/react-router'
import { useState } from 'react'
import { LoginPage, unavailableMessage } from './auth/LoginPage'
import { loginPath, logout, safeRedirect, sessionQueryKey, sessionQueryOptions } from './auth/session'
import { StatusPage } from './status/StatusPage'

type RouterContext = { queryClient: QueryClient }

const appName = 'Control de gastos'
const primaryButton =
  'press inline-flex h-12 items-center rounded-full bg-hoja px-7 text-base font-semibold text-noche hover:bg-hoja/90'
const renderError = 'Algo falló al mostrar esta pantalla.'

const rootRoute = createRootRouteWithContext<RouterContext>()({
  // A phone-width column, centered on wide screens, padded away from the notch and the
  // home indicator.
  component: () => (
    <div className="mx-auto flex min-h-dvh w-full max-w-[430px] flex-col pt-[calc(1rem+env(safe-area-inset-top,0px))] pr-[max(1.5rem,env(safe-area-inset-right,0px))] pb-[calc(2rem+env(safe-area-inset-bottom,0px))] pl-[max(1.5rem,env(safe-area-inset-left,0px))]">
      <Outlet />
    </div>
  ),
})

const loginRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: loginPath,
  // The target comes from the URL: keep it only if it is a path of this app. The key is
  // always set, even to undefined: an omitted key would let the raw, unchecked value from
  // the URL through, because a route's search is merged over its parent's.
  validateSearch: (search: Record<string, unknown>): { redirect?: string } => {
    const target = safeRedirect(search.redirect)
    return { redirect: target === '/' ? undefined : target }
  },
  beforeLoad: async ({ context, search }) => {
    // If the API is down, show the form anyway: trying to sign in will say so.
    const session = await context.queryClient.query(sessionQueryOptions).catch(() => null)
    if (session) throw redirect({ href: safeRedirect(search.redirect) })
  },
  component: function LoginRoute() {
    const { redirect } = loginRoute.useSearch()
    return <LoginPage redirect={redirect} />
  },
})

// Pathless layout: every route under it requires a session.
const authenticatedRoute = createRoute({
  getParentRoute: () => rootRoute,
  id: 'authenticated',
  beforeLoad: async ({ context, location }) => {
    // Throws when the API cannot be reached; errorComponent below handles that.
    const session = await context.queryClient.query(sessionQueryOptions)
    if (!session) {
      throw redirect({
        to: loginPath,
        // Remember where the user was going, so login can bring them back.
        search: location.href === '/' ? {} : { redirect: location.href },
      })
    }
    return { session }
  },
  component: AuthenticatedLayout,
  // A failure here replaces the whole layout, so the error stands on its own.
  errorComponent: () => <ErrorScreen message={unavailableMessage} />,
})

function AuthenticatedLayout() {
  const { session } = authenticatedRoute.useRouteContext()
  const queryClient = useQueryClient()
  const router = useRouter()
  const [leaving, setLeaving] = useState(false)

  async function signOut() {
    setLeaving(true)
    try {
      await logout()
    } catch {
      // The API could not delete the cookie, so it may stay in the browser until it expires.
      // This device forgets the session anyway: being stuck signed in is worse.
    }
    // Nothing cached for this user may be shown to the next one.
    queryClient.clear()
    queryClient.setQueryData(sessionQueryKey, null)
    await router.navigate({ to: loginPath })
  }

  return (
    <>
      <header className="flex min-h-11 items-center justify-between gap-4">
        <p className="shrink-0 text-[17px] font-semibold">{appName}</p>
        <div className="flex min-w-0 items-center gap-3">
          <span className="truncate text-[15px] text-niebla">{session.username}</span>
          <button
            type="button"
            onClick={signOut}
            disabled={leaving}
            className="press h-11 shrink-0 rounded-full border border-niebla/40 px-4 text-base font-semibold hover:border-hoja disabled:opacity-60"
          >
            {leaving ? 'Saliendo…' : 'Salir'}
          </button>
        </div>
      </header>
      <main className="mt-10">
        <Outlet />
      </main>
    </>
  )
}

/** Shown while a slow route check runs, so the screen is never blank. */
function PendingScreen() {
  return (
    <main className="pt-8">
      <p className="text-[17px] font-semibold">{appName}</p>
      <p role="status" className="mt-8 text-[17px] font-medium text-niebla">
        Cargando…
      </p>
    </main>
  )
}

function RetryButton() {
  const router = useRouter()
  const [retrying, setRetrying] = useState(false)

  async function retry() {
    setRetrying(true)
    try {
      // Re-runs the route guards and loaders: if the server is back, the screen comes back.
      await router.invalidate()
    } finally {
      setRetrying(false)
    }
  }

  return (
    <button
      type="button"
      onClick={retry}
      disabled={retrying}
      className={`${primaryButton} mt-6 disabled:opacity-60`}
    >
      {retrying ? 'Reintentando…' : 'Reintentar'}
    </button>
  )
}

/**
 * A calm full-screen error that still says where you are, with a way forward. For errors
 * outside the authenticated layout, where nothing else on screen names the app.
 */
function ErrorScreen({ message }: { message: string }) {
  return (
    <main className="pt-8">
      <p className="text-[17px] font-semibold">{appName}</p>
      <p role="alert" className="mt-8 text-[17px] font-medium">
        {message}
      </p>
      <RetryButton />
    </main>
  )
}

/**
 * The same error inside the authenticated layout, which already renders the app name and
 * the <main>: the message takes the place of the screen title.
 */
function InlineError({ message }: { message: string }) {
  return (
    <section>
      <div role="alert">
        <h1 className="text-[2rem] leading-tight font-medium">{message}</h1>
      </div>
      <RetryButton />
    </section>
  )
}

function NotFound() {
  return (
    <main className="pt-8">
      <p className="text-[17px] font-semibold">{appName}</p>
      <h1 className="mt-8 text-[17px] font-medium">Página no encontrada</h1>
      <Link to="/" className={`${primaryButton} mt-6`}>
        Volver al estado del sistema
      </Link>
    </main>
  )
}

const statusRoute = createRoute({
  getParentRoute: () => authenticatedRoute,
  path: '/',
  component: StatusPage,
  // Every child of the authenticated layout needs this: the default error screen would
  // nest a second <main> and app name inside the layout.
  errorComponent: () => <InlineError message={renderError} />,
})

const routeTree = rootRoute.addChildren([loginRoute, authenticatedRoute.addChildren([statusRoute])])

export function createAppRouter(queryClient: QueryClient) {
  return createRouter({
    routeTree,
    context: { queryClient },
    defaultNotFoundComponent: NotFound,
    // The router's own pendingMs and pendingMinMs stay: fast loads never flash this screen.
    defaultPendingComponent: PendingScreen,
    // Without this, an unexpected error would show the router's own screen, in English.
    // Children of the authenticated layout override it with InlineError.
    defaultErrorComponent: () => <ErrorScreen message={renderError} />,
  })
}

declare module '@tanstack/react-router' {
  interface Register {
    router: ReturnType<typeof createAppRouter>
  }
}
