import { useAuth } from '../auth/AuthContext'

const dashboardStats = [
  { label: 'Protected routes', value: '7', caption: 'Login plus six authenticated app sections are now wired.' },
  { label: 'Seeded roles', value: '3', caption: 'Admin, InventoryManager, and Viewer demo accounts are ready.' },
  { label: 'Phase', value: '1', caption: 'Business workflows intentionally remain placeholder-only for now.' },
]

export function DashboardPage() {
  const { user } = useAuth()

  return (
    <>
      <header className="topbar">
        <div>
          <span className="eyebrow">Phase 1 dashboard</span>
          <h2 className="page-title">Welcome back, {user?.displayName.split(' ')[0]}.</h2>
          <p className="page-copy">
            The foundation is in place: JWT authentication, role-aware navigation, protected routes, and
            placeholder workspace sections ready for business logic in the next phase.
          </p>
        </div>

        <div className="status-chip">
          <span className="status-dot" aria-hidden="true" />
          Auth foundation active
        </div>
      </header>

      <section className="panel-grid">
        <article className="surface hero-panel">
          <span className="eyebrow">Current scope</span>
          <h3>Authentication and application structure are ready for feature work.</h3>
          <p className="page-copy">
            Use the left navigation to confirm role-based access. Viewer accounts can open read-only areas,
            while Admin and InventoryManager accounts can reach management sections.
          </p>

          <div className="hero-actions">
            <span className="inline-code">Role: {user?.role}</span>
            <span className="inline-code">JWT-backed session</span>
            <span className="inline-code">SQL Server + EF Core</span>
          </div>
        </article>

        <aside className="surface stat-panel">
          <span className="eyebrow">Next phase</span>
          <h3>Where we can go from here</h3>
          <p className="muted">Product setup, batch intake, expiry alerts, and reporting can now layer onto this shell.</p>
        </aside>

        <div className="stats-grid">
          {dashboardStats.map((item) => (
            <article key={item.label} className="stat-card">
              <div className="stat-label">{item.label}</div>
              <div className="stat-value">{item.value}</div>
              <p className="stat-caption">{item.caption}</p>
            </article>
          ))}
        </div>
      </section>
    </>
  )
}
