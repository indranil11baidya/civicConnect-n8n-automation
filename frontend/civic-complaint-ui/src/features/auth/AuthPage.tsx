import { useState, type FormEvent } from 'react'
import {
  ArrowRight,
  Eye,
  EyeOff,
  Landmark,
  LockKeyhole,
  Mail,
  MapPin,
  ShieldCheck,
  UserRound,
} from 'lucide-react'
import Swal from 'sweetalert2'
import {
  bootstrapAdmin,
  login,
  signUp,
  type AuthSession,
} from './authApi'

interface AuthPageProps {
  onAuthenticated: (session: AuthSession) => void
}

type AuthMode = 'login' | 'signup' | 'bootstrap'
const bootstrapSetupEnabled =
  import.meta.env.VITE_ENABLE_ADMIN_BOOTSTRAP === 'true'

function AuthPage({ onAuthenticated }: AuthPageProps) {
  const [mode, setMode] = useState<AuthMode>('login')
  const [fullName, setFullName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [bootstrapToken, setBootstrapToken] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const isSignUp = mode === 'signup'
  const isBootstrap = mode === 'bootstrap'

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if ((isSignUp || isBootstrap) && password !== confirmPassword) {
      await Swal.fire({
        icon: 'warning',
        title: 'Passwords do not match',
        text: 'Please enter the same password in both fields.',
        confirmButtonColor: '#1d4ed8',
      })
      return
    }

    setIsSubmitting(true)
    try {
      const session = isBootstrap
        ? await bootstrapAdmin({ fullName, email, password, bootstrapToken })
        : isSignUp
          ? await signUp({ fullName, email, password })
          : await login({ email, password })

      await Swal.fire({
        icon: 'success',
        title: isBootstrap
          ? 'Administrator created'
          : isSignUp
            ? 'Account created'
            : 'Welcome back',
        text: isBootstrap
          ? 'The first administrator is ready. You are now signed in.'
          : isSignUp
            ? 'Your account is ready. You are now signed in.'
            : 'You have successfully signed in.',
        timer: 1400,
        showConfirmButton: false,
      })
      onAuthenticated(session)
    } catch (error) {
      await Swal.fire({
        icon: 'error',
        title: isBootstrap
          ? 'Administrator setup failed'
          : isSignUp
            ? 'Unable to create account'
            : 'Sign in failed',
        text:
          error instanceof Error
            ? error.message
            : 'Please check your details and try again.',
        confirmButtonColor: '#1d4ed8',
      })
    } finally {
      setIsSubmitting(false)
    }
  }

  function changeMode(nextMode: AuthMode) {
    setMode(nextMode)
    setConfirmPassword('')
  }

  return (
    <main className="min-h-screen bg-slate-50 lg:grid lg:grid-cols-2">
      <section className="relative flex min-h-[310px] flex-col overflow-hidden bg-gradient-to-br from-slate-950 via-blue-950 to-blue-800 px-7 py-8 text-white sm:px-12 lg:min-h-screen lg:px-16 lg:py-12">
        <div className="absolute -right-28 top-24 h-80 w-80 rounded-full border border-white/10" />
        <div className="absolute -right-12 top-40 h-48 w-48 rounded-full border border-white/10" />
        <div className="absolute -bottom-36 -left-20 h-80 w-80 rounded-full bg-blue-500/10 blur-2xl" />

        <div className="relative flex items-center gap-3">
          <div className="rounded-xl bg-white/10 p-2.5">
            <Landmark size={26} className="text-blue-200" />
          </div>
          <span className="text-xl font-bold tracking-tight">CivicConnect</span>
        </div>

        <div className="relative my-auto max-w-xl py-12">
          <div className="mb-6 inline-flex items-center gap-2 rounded-full border border-white/15 bg-white/10 px-3 py-1.5 text-sm text-blue-100">
            <MapPin size={15} />
            A better way to shape your community
          </div>
          <h1 className="text-4xl font-semibold leading-tight tracking-tight sm:text-5xl">
            Your voice can
            <span className="block text-blue-300">make a difference.</span>
          </h1>
          <p className="mt-5 max-w-md text-base leading-7 text-blue-100/80">
            Report local issues, follow their progress, and help build a
            community that works better for everyone.
          </p>

          <div className="mt-10 flex items-center gap-3 rounded-2xl border border-white/10 bg-white/5 p-4">
            <div className="rounded-xl bg-emerald-400/15 p-2.5">
              <ShieldCheck size={23} className="text-emerald-300" />
            </div>
            <div>
              <p className="text-sm font-semibold">Your account is protected</p>
              <p className="mt-0.5 text-xs text-blue-100/70">
                Secure sign-in keeps your community updates in one place.
              </p>
            </div>
          </div>
        </div>

        <p className="relative text-xs text-blue-100/60">
          CivicConnect · Making local action easier
        </p>
      </section>

      <section className="flex items-center justify-center px-5 py-10 sm:px-10 lg:px-14">
        <div className="w-full max-w-md">
          <div className="mb-8 lg:hidden">
            <p className="text-sm font-semibold text-blue-700">CivicConnect</p>
          </div>
          <div className="mb-8">
            <p className="text-sm font-semibold uppercase tracking-[0.16em] text-blue-700">
              {isBootstrap
                ? 'One-time setup'
                : isSignUp
                  ? 'Get started'
                  : 'Welcome back'}
            </p>
            <h2 className="mt-2 text-3xl font-bold tracking-tight text-slate-900">
              {isBootstrap
                ? 'Create the first administrator'
                : isSignUp
                  ? 'Create your account'
                  : 'Sign in to your account'}
            </h2>
            <p className="mt-2 text-sm text-slate-500">
              {isBootstrap
                ? 'Enter the one-time setup token configured by the system operator.'
                : isSignUp
                  ? 'Join your neighbors and make a difference locally.'
                  : 'Enter your details to continue to CivicConnect.'}
            </p>
          </div>

          {!isBootstrap && (
            <div className="mb-6 grid grid-cols-2 rounded-xl bg-slate-100 p-1">
              <button
                type="button"
                onClick={() => changeMode('login')}
                className={`rounded-lg px-4 py-2.5 text-sm font-semibold transition ${
                  !isSignUp
                    ? 'bg-gradient-to-r from-blue-600 to-indigo-600 text-white shadow-md'
                    : 'text-blue-700 hover:bg-blue-50 hover:text-blue-900'
                }`}
              >
                Sign in
              </button>
              <button
                type="button"
                onClick={() => changeMode('signup')}
                className={`rounded-lg px-4 py-2.5 text-sm font-semibold transition ${
                  isSignUp
                    ? 'bg-gradient-to-r from-blue-600 to-indigo-600 text-white shadow-md'
                    : 'text-blue-700 hover:bg-blue-50 hover:text-blue-900'
                }`}
              >
                Create account
              </button>
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-4">
            {(isSignUp || isBootstrap) && (
              <label className="block">
                <span className="mb-1.5 block text-sm font-medium text-slate-700">
                  Full name
                </span>
                <span className="relative block">
                  <UserRound
                    size={18}
                    className="pointer-events-none absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-400"
                  />
                  <input
                    required
                    maxLength={120}
                    autoComplete="name"
                    value={fullName}
                    onChange={(event) => setFullName(event.target.value)}
                    placeholder="Your name"
                    className="w-full rounded-xl border border-slate-200 bg-white py-3 pl-11 pr-4 text-sm text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-4 focus:ring-blue-500/10"
                  />
                </span>
              </label>
            )}

            <label className="block">
              <span className="mb-1.5 block text-sm font-medium text-slate-700">
                Email address
              </span>
              <span className="relative block">
                <Mail
                  size={18}
                  className="pointer-events-none absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-400"
                />
                <input
                  required
                  type="email"
                  maxLength={254}
                  autoComplete="email"
                  value={email}
                  onChange={(event) => setEmail(event.target.value)}
                  placeholder="you@example.com"
                  className="w-full rounded-xl border border-slate-200 bg-white py-3 pl-11 pr-4 text-sm text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-4 focus:ring-blue-500/10"
                />
              </span>
            </label>

            <label className="block">
              <span className="mb-1.5 block text-sm font-medium text-slate-700">
                Password
              </span>
              <span className="relative block">
                <LockKeyhole
                  size={18}
                  className="pointer-events-none absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-400"
                />
                <input
                  required
                  type={showPassword ? 'text' : 'password'}
                  minLength={isSignUp || isBootstrap ? 8 : undefined}
                  maxLength={128}
                  autoComplete={
                    isSignUp || isBootstrap ? 'new-password' : 'current-password'
                  }
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  placeholder={
                    isSignUp || isBootstrap ? 'At least 8 characters' : 'Your password'
                  }
                  className="w-full rounded-xl border border-slate-200 bg-white py-3 pl-11 pr-12 text-sm text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-4 focus:ring-blue-500/10"
                />
                <button
                  type="button"
                  onClick={() => setShowPassword((visible) => !visible)}
                  aria-label={showPassword ? 'Hide password' : 'Show password'}
                  className="absolute right-3.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-700"
                >
                  {showPassword ? <EyeOff size={18} /> : <Eye size={18} />}
                </button>
              </span>
            </label>

            {(isSignUp || isBootstrap) && (
              <label className="block">
                <span className="mb-1.5 block text-sm font-medium text-slate-700">
                  Confirm password
                </span>
                <span className="relative block">
                  <LockKeyhole
                    size={18}
                    className="pointer-events-none absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-400"
                  />
                  <input
                    required
                    type={showPassword ? 'text' : 'password'}
                    minLength={8}
                    maxLength={128}
                    autoComplete="new-password"
                    value={confirmPassword}
                    onChange={(event) => setConfirmPassword(event.target.value)}
                    placeholder="Re-enter your password"
                    className="w-full rounded-xl border border-slate-200 bg-white py-3 pl-11 pr-4 text-sm text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-4 focus:ring-blue-500/10"
                  />
                </span>
              </label>
            )}

            {isBootstrap && (
              <label className="block">
                <span className="mb-1.5 block text-sm font-medium text-slate-700">
                  One-time setup token
                </span>
                <span className="relative block">
                  <ShieldCheck
                    size={18}
                    className="pointer-events-none absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-400"
                  />
                  <input
                    required
                    minLength={32}
                    autoComplete="off"
                    value={bootstrapToken}
                    onChange={(event) => setBootstrapToken(event.target.value)}
                    className="w-full rounded-xl border border-slate-200 bg-white py-3 pl-11 pr-4 text-sm text-slate-900 outline-none transition focus:border-blue-500 focus:ring-4 focus:ring-blue-500/10"
                  />
                </span>
              </label>
            )}

            <button
              type="submit"
              disabled={isSubmitting}
              className="group mt-2 flex w-full items-center justify-center gap-2 rounded-xl bg-blue-700 px-4 py-3.5 text-sm font-semibold text-white shadow-lg shadow-blue-700/15 transition hover:bg-blue-800 disabled:cursor-not-allowed disabled:opacity-60"
            >
              {isSubmitting
                ? 'Please wait...'
                : isBootstrap
                  ? 'Create first administrator'
                  : isSignUp
                    ? 'Create account'
                    : 'Sign in'}
              {!isSubmitting && (
                <ArrowRight
                  size={17}
                  className="transition-transform group-hover:translate-x-0.5"
                />
              )}
            </button>
          </form>

          <div className="mt-5 text-center">
            {isBootstrap ? (
              <button
                type="button"
                onClick={() => changeMode('login')}
                className="text-sm font-semibold text-blue-700 hover:text-blue-900"
              >
                Back to sign in
              </button>
            ) : bootstrapSetupEnabled ? (
              <button
                type="button"
                onClick={() => changeMode('bootstrap')}
                className="text-sm font-semibold text-blue-700 hover:text-blue-900"
              >
                First-time administrator setup
              </button>
            ) : null}
          </div>

          <p className="mt-6 text-center text-xs leading-5 text-slate-400">
            By continuing, you agree to use CivicConnect respectfully and
            provide accurate information.
          </p>
        </div>
      </section>
    </main>
  )
}

export default AuthPage
