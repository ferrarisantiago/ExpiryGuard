import type { AuthSession, LoginRequest } from '../types/auth'

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL as string | undefined)?.replace(/\/$/, '') ?? ''

export async function loginRequest(payload: LoginRequest): Promise<AuthSession> {
  const response = await fetch(`${apiBaseUrl}/api/auth/login`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(payload),
  })

  const body = (await response.json().catch(() => null)) as
    | { message?: string }
    | AuthSession
    | null

  if (!response.ok) {
    throw new Error(body && 'message' in body && body.message ? body.message : 'Unable to sign in.')
  }

  return body as AuthSession
}
