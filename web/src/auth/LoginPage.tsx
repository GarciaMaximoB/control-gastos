import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useRouter } from '@tanstack/react-router'
import { useRef, useState, type FormEvent, type KeyboardEvent } from 'react'
import { login, LoginError, safeRedirect, sessionQueryKey, type LoginFailure } from './session'

export const unavailableMessage =
  'No se pudo conectar con el servidor. Conviene revisar la conexión y volver a intentar.'

const messages: Record<LoginFailure, string> = {
  invalid: 'Usuario o contraseña incorrectos.',
  tooManyAttempts: 'Demasiados intentos seguidos. Se puede volver a probar en un minuto.',
  unavailable: unavailableMessage,
}

type MissingField = 'username' | 'password'

const missingMessages: Record<MissingField, string> = {
  username: 'Falta el usuario.',
  password: 'Falta la contraseña.',
}

// The field being answered is the only thing in farol: its text, caret and underline. The
// text and the underline share one transition, so they change color together.
const field = 'flex items-center gap-3 border-b-2 border-niebla/40 transition-colors duration-150 ease-foco has-[input:focus]:border-farol'
// The height is fixed (3.25rem, what the 2rem text needs) instead of coming from the font
// size, so the masked password can use smaller dots without the field changing height when
// "Mostrar" reveals it. A single-line input centers its text vertically in that height.
// Masked, the dots are 1.25rem with air between them: at 2rem they were bigger than the
// username's letters. 1.25rem also stays over 16px, below which iOS zooms in on focus.
const input = 'h-13 min-w-0 flex-1 bg-transparent text-[2rem] leading-tight font-medium text-niebla caret-farol outline-none transition-colors duration-150 ease-foco focus:text-farol [&[type=password]]:text-[1.25rem] [&[type=password]]:tracking-[0.2em]'
const label = 'block text-[17px] font-medium'

// A tap on a button would otherwise move focus away from the field and close the keyboard.
const keepFocus = (e: { preventDefault(): void }) => e.preventDefault()

export function LoginPage({ redirect }: { redirect?: string }) {
  const queryClient = useQueryClient()
  const router = useRouter()
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [missing, setMissing] = useState<MissingField | null>(null)
  const usernameRef = useRef<HTMLInputElement>(null)
  const passwordRef = useRef<HTMLInputElement>(null)

  const signIn = useMutation({
    mutationFn: (credentials: { username: string; password: string }) =>
      login(credentials.username, credentials.password),
    onSuccess: (session) => {
      // The guard reads this instead of asking the API again.
      queryClient.setQueryData(sessionQueryKey, session)
      // Checked again right where it is used: an unchecked target here is an open redirect.
      router.history.push(safeRedirect(redirect))
    },
    onError: (error) => {
      if (error instanceof LoginError && error.reason === 'invalid') {
        // The username is usually right; the password is what gets retyped.
        setPassword('')
        passwordRef.current?.focus()
      }
    },
  })

  const failure: LoginFailure | null = !signIn.error
    ? null
    : signIn.error instanceof LoginError
      ? signIn.error.reason
      : 'unavailable'

  function onSubmit(e: FormEvent) {
    e.preventDefault()
    // An empty field is not worth a request (and one of the five attempts per minute).
    if (!username.trim()) return reportMissing('username', usernameRef.current)
    if (!password) return reportMissing('password', passwordRef.current)
    setMissing(null)
    signIn.mutate({ username: username.trim(), password })
  }

  function reportMissing(name: MissingField, element: HTMLInputElement | null) {
    signIn.reset()
    setMissing(name)
    element?.focus()
  }

  function onUsernameKeyDown(e: KeyboardEvent<HTMLInputElement>) {
    // Enter on the username moves on instead of submitting half a form.
    if (e.key === 'Enter' && !e.nativeEvent.isComposing) {
      e.preventDefault()
      passwordRef.current?.focus()
    }
  }

  // Editing means the user is acting on the error; it no longer applies.
  function clearError() {
    if (signIn.error) signIn.reset()
    setMissing(null)
  }

  const errorMessage = missing ? missingMessages[missing] : failure && messages[failure]
  const describedBy = errorMessage ? 'login-error' : undefined

  return (
    // Fills the root frame's height: the app name at the top, the form pushed to the bottom
    // so it sits right above the on-screen keyboard. On a short viewport (keyboard open) the
    // name shrinks to one line and the gaps tighten, so the field and Entrar stay in view.
    <main className="flex flex-1 flex-col">
      <div className="pt-6 short:pt-0">
        {/* Two block lines on purpose; the space between them keeps the accessible name
            "Control de gastos" instead of "Controlde gastos". */}
        <h1 className="text-[clamp(2.5rem,13vw,3.25rem)] leading-[1.05] font-semibold tracking-tight text-hoja short:text-[1.75rem]">
          <span className="block short:inline">Control</span>{' '}
          <span className="block short:inline">de gastos</span>
        </h1>
        <p className="mt-3 text-[17px] text-niebla short:mt-1 short:text-[15px]">Inicio de sesión</p>
      </div>

      <form noValidate onSubmit={onSubmit} className="mt-auto pt-10 short:pt-6">
        <label htmlFor="username" className={label}>
          Usuario
        </label>
        <div className={`${field} mt-2`}>
          <input
            id="username"
            name="username"
            ref={usernameRef}
            type="text"
            autoComplete="username"
            autoCapitalize="none"
            autoCorrect="off"
            spellCheck={false}
            enterKeyHint="next"
            autoFocus
            value={username}
            onChange={(e) => {
              setUsername(e.target.value)
              clearError()
            }}
            onKeyDown={onUsernameKeyDown}
            aria-invalid={failure === 'invalid' || missing === 'username' || undefined}
            aria-describedby={describedBy}
            className={input}
          />
        </div>

        <label htmlFor="password" className={`${label} mt-7 short:mt-5`}>
          Contraseña
        </label>
        <div className={`${field} mt-2`}>
          <input
            id="password"
            name="password"
            ref={passwordRef}
            type={showPassword ? 'text' : 'password'}
            autoComplete="current-password"
            autoCapitalize="none"
            autoCorrect="off"
            spellCheck={false}
            enterKeyHint="go"
            value={password}
            onChange={(e) => {
              setPassword(e.target.value)
              clearError()
            }}
            aria-invalid={failure === 'invalid' || missing === 'password' || undefined}
            aria-describedby={describedBy}
            className={input}
          />
          {/* The accessible name changes with the visible text instead of using aria-pressed:
              a toggle with aria-pressed must keep a fixed name, and a fixed "Mostrar" would
              not match the visible "Ocultar". */}
          <button
            type="button"
            onMouseDown={keepFocus}
            onClick={() => setShowPassword((shown) => !shown)}
            aria-controls="password"
            aria-label={showPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'}
            className="press -mr-2 h-11 shrink-0 rounded-full px-2 text-[15px] text-niebla"
          >
            {showPassword ? 'Ocultar' : 'Mostrar'}
          </button>
        </div>

        <p id="login-error" aria-live="polite" className="mt-3 min-h-[1.5em] text-[15px] text-error">
          {errorMessage}
        </p>

        <button
          type="submit"
          onMouseDown={keepFocus}
          disabled={signIn.isPending}
          className="press mt-4 h-12 short:mt-3 rounded-full bg-hoja px-7 text-base font-semibold text-noche hover:bg-hoja/90 disabled:opacity-60"
        >
          {signIn.isPending ? 'Entrando…' : 'Entrar'}
        </button>
      </form>
    </main>
  )
}
