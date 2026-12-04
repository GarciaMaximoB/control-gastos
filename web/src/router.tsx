import { createRootRoute, createRoute, createRouter, Link, Outlet } from '@tanstack/react-router'
import { StatusPage } from './status/StatusPage'

const rootRoute = createRootRoute({
  component: () => (
    <main className="mx-auto max-w-md p-4">
      <Outlet />
    </main>
  ),
})

const statusRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: StatusPage,
})

const routeTree = rootRoute.addChildren([statusRoute])

function NotFound() {
  return (
    <div className="space-y-2">
      <h1 className="text-xl font-semibold">Página no encontrada</h1>
      <Link to="/" className="text-blue-700 underline">
        Volver al estado del sistema
      </Link>
    </div>
  )
}

export const router = createRouter({
  routeTree,
  defaultNotFoundComponent: NotFound,
})

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }
}
