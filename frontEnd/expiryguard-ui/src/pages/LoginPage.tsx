import { useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import type { LoginRequest } from '../types/auth'

const demoUsers = [
  { label: 'Admin', email: 'admin@local', password: 'Password123!' },
  { label: 'Inventory Manager', email: 'manager@local', password: 'Password123!' },
  { label: 'Viewer', email: 'viewer@local', password: 'Password123!' },
]

type LocationState = {
  from?: string
}

export function LoginPage() {
  const navigate = useNavigate()
  const location = useLocation()
  const { login } = useAuth()
  const [form, setForm] = useState<LoginRequest>({
    email: demoUsers[0].email,
    password: demoUsers[0].password,
  })
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [error, setError] = useState('')

  const targetPath = (location.state as LocationState | null)?.from ?? '/'

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    setIsSubmitting(true)

    try {
      await login(form)
      navigate(targetPath, { replace: true })
    } catch (submitError) {
      setError(submitError instanceof Error ? submitError.message : 'Unable to sign in.')
    } finally {
      setIsSubmitting(false)
    }
  }

  function fillDemoUser(email: string, password: string) {
    setForm({ email, password })
    setError('')
  }

  return (
    <main className="auth-shell">
      <section className="auth-card">
        <div className="auth-intro">
          <div className="brand-mark">EG</div>
          <span className="eyebrow">ExpiryGuard Phase 2</span>
          <h1>Work inside a secure, role-aware inventory workspace.</h1>
          <p>
            Authentication remains the foundation, and now products, suppliers, and batches are available on top
            of it with role-aware access.
          </p>

          <ul className="auth-feature-list">
            <li>JWT authentication backed by ASP.NET Core Web API.</li>
            <li>SQL Server persistence through Entity Framework Core.</li>
            <li>CRUD workflows for products, suppliers, and batches with role-based permissions.</li>
          </ul>
        </div>

        <div className="auth-form-panel">
          <h2>Sign in</h2>
          <p>Use one of the seeded demo accounts or enter the credentials manually.</p>

          <form className="auth-form" onSubmit={handleSubmit}>
            <div className="field">
              <label htmlFor="email">Email</label>
              <input
                id="email"
                type="email"
                autoComplete="username"
                value={form.email}
                onChange={(event) => setForm((current) => ({ ...current, email: event.target.value }))}
                required
              />
            </div>

            <div className="field">
              <label htmlFor="password">Password</label>
              <input
                id="password"
                type="password"
                autoComplete="current-password"
                value={form.password}
                onChange={(event) => setForm((current) => ({ ...current, password: event.target.value }))}
                required
              />
            </div>

            <div className="helper-row">
              <span>Password for all demo users:</span>
              <span className="inline-code">Password123!</span>
            </div>

            {error ? <div className="error-banner">{error}</div> : null}

            <div className="button-row">
              <button type="submit" className="button-primary" disabled={isSubmitting}>
                {isSubmitting ? 'Signing in...' : 'Enter workspace'}
              </button>
            </div>
          </form>

          <div className="demo-grid" aria-label="Demo account shortcuts">
            <div className="demo-title">Demo users</div>

            {demoUsers.map((user) => (
              <button
                key={user.email}
                type="button"
                className="button-secondary demo-button"
                onClick={() => fillDemoUser(user.email, user.password)}
              >
                <span>
                  <strong>{user.label}</strong>
                  <span className="muted">{user.email}</span>
                </span>
              </button>
            ))}
          </div>
        </div>
      </section>
    </main>
  )
}
