import { MutationCache, QueryCache, QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider } from '@tanstack/react-router'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { sessionQueryKey, UnauthorizedError } from './auth/session'
import './index.css'
import { createAppRouter } from './router'

// Any query or mutation that gets a 401 means the session expired (the token lasts 30 days).
// Forget the session and re-run the route guards: they send the user to the login screen,
// remembering where they were.
function onApiError(error: unknown) {
  if (!(error instanceof UnauthorizedError)) return
  queryClient.setQueryData(sessionQueryKey, null)
  void router.invalidate()
}

const queryClient = new QueryClient({
  queryCache: new QueryCache({ onError: onApiError }),
  mutationCache: new MutationCache({ onError: onApiError }),
})

// The router is created here, not in router.tsx, because the query client and the router
// need each other: the guards read the session from the client, and the client's error
// handler invalidates the router.
const router = createAppRouter(queryClient)

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>
  </StrictMode>,
)
