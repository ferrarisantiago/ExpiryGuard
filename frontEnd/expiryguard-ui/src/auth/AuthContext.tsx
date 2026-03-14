import { createContext, useContext, useEffect, useState } from 'react'
import { loginRequest } from '../api/authApi'
import type { AuthSession, LoginRequest } from '../types/auth'

type AuthContextValue = {
  isAuthenticated: boolean
  isLoading: boolean
  session: AuthSession | null
  token: string | null
  user: AuthSession['user'] | null
  login: (payload: LoginRequest) => Promise<void>
  logout: () => void
}

const sessionStorageKey = 'expiryguard.auth.session'

const AuthContext = createContext<AuthContextValue | undefined>(undefined)

function isSessionActive(session: AuthSession | null) {
  if (!session?.accessToken) {
    return false
  }

  const expiresAt = Date.parse(session.expiresAtUtc)

  if (Number.isNaN(expiresAt)) {
    return false
  }

  return expiresAt > Date.now()
}

function readSession(): AuthSession | null {
  const value = window.localStorage.getItem(sessionStorageKey)

  if (!value) {
    return null
  }

  try {
    const parsed = JSON.parse(value) as AuthSession

    if (!isSessionActive(parsed)) {
      window.localStorage.removeItem(sessionStorageKey)
      return null
    }

    return parsed
  } catch {
    window.localStorage.removeItem(sessionStorageKey)
    return null
  }
}

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [session, setSession] = useState<AuthSession | null>(null)
  const [isLoading, setIsLoading] = useState(true)

  useEffect(() => {
    setSession(readSession())
    setIsLoading(false)
  }, [])

  useEffect(() => {
    if (!session) {
      return
    }

    const expiresAt = Date.parse(session.expiresAtUtc)

    if (Number.isNaN(expiresAt)) {
      window.localStorage.removeItem(sessionStorageKey)
      setSession(null)
      return
    }

    const timeoutMs = expiresAt - Date.now()

    if (timeoutMs <= 0) {
      window.localStorage.removeItem(sessionStorageKey)
      setSession(null)
      return
    }

    const timer = window.setTimeout(() => {
      window.localStorage.removeItem(sessionStorageKey)
      setSession(null)
    }, timeoutMs)

    return () => {
      window.clearTimeout(timer)
    }
  }, [session])

  async function login(payload: LoginRequest) {
    const nextSession = await loginRequest(payload)
    window.localStorage.setItem(sessionStorageKey, JSON.stringify(nextSession))
    setSession(nextSession)
  }

  function logout() {
    window.localStorage.removeItem(sessionStorageKey)
    setSession(null)
  }

  const value: AuthContextValue = {
    isAuthenticated: isSessionActive(session),
    isLoading,
    session,
    token: session?.accessToken ?? null,
    user: session?.user ?? null,
    login,
    logout,
  }

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const context = useContext(AuthContext)

  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider.')
  }

  return context
}
