export interface AuthSession {
  accessToken: string
  tokenType: string
  expiresAt: string
  userId: string
  fullName: string
  email: string
  role: string
  departmentId: string | null
}

interface Credentials {
  email: string
  password: string
}

interface SignUpCredentials extends Credentials {
  fullName: string
}

interface BootstrapCredentials extends SignUpCredentials {
  bootstrapToken: string
}

const apiBaseUrl = (import.meta.env.VITE_API_URL ?? '').replace(/\/$/, '')

function getErrorMessage(body: unknown, status: number): string {
  if (status === 502) {
    return "The frontend proxy could not reach the API. Restart Vite with VITE_API_PROXY_TARGET=http://localhost:5255, or set it to the API's actual port."
  }

  if (typeof body !== 'object' || body === null) {
    return `Authentication API returned HTTP ${status}. Check that the frontend points to the same API instance as Swagger.`
  }

  if ('errors' in body && typeof body.errors === 'object' && body.errors !== null) {
    const messages = Object.values(body.errors)
      .flatMap((value) => (Array.isArray(value) ? value : []))
      .filter((value): value is string => typeof value === 'string')

    if (messages.length > 0) return messages.join('\n')
  }

  if ('title' in body && typeof body.title === 'string') {
    return body.title
  }

  return `Authentication API returned HTTP ${status}. Check that the frontend points to the same API instance as Swagger.`
}

async function postAuth<TRequest>(
  endpoint: string,
  request: TRequest,
): Promise<AuthSession> {
  const response = await fetch(`${apiBaseUrl}/api/auth/${endpoint}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  })

  const body: unknown = await response.json().catch(() => null)
  if (!response.ok) {
    throw new Error(getErrorMessage(body, response.status))
  }

  return body as AuthSession
}

export function login(credentials: Credentials): Promise<AuthSession> {
  return postAuth('login', credentials)
}

export function signUp(credentials: SignUpCredentials): Promise<AuthSession> {
  return postAuth('register', credentials)
}

export function bootstrapAdmin(
  credentials: BootstrapCredentials,
): Promise<AuthSession> {
  return postAuth('bootstrap-admin', credentials)
}
