import { useAuth } from '../auth/AuthContext'

const dashboardStats = [
  { label: 'Protected routes', value: '7', caption: 'Login plus six authenticated app sections are wired into the shell.' },
  { label: 'Seeded roles', value: '3', caption: 'Admin, InventoryManager, and Viewer demo accounts are ready.' },
  { label: 'Phase', value: '2', caption: 'Products, suppliers, and batches now support real CRUD workflows.' },
]

export function DashboardPage() {
  const { user } = useAuth()

  return (
    <>
      <header className="topbar">
        <div>
          <span className="eyebrow">Phase 2 dashboard</span>
          <h2 className="page-title">Welcome back, {user?.displayName.split(' ')[0]}.</h2>
          <p className="page-copy">
            ExpiryGuard now combines the Phase 1 auth foundation with live inventory CRUD for products,
            suppliers, and batches, all gated by role-aware permissions.
          </p>
        </div>

        <div className="status-chip">
          <span className="status-dot" aria-hidden="true" />
          Inventory workflows live
        </div>
      </header>

      <section className="panel-grid">
        <article className="surface hero-panel">
          <span className="eyebrow">Current scope</span>
          <h3>Inventory setup and traceability are now active inside the secured workspace.</h3>
          <p className="page-copy">
            Admin users can manage everything, InventoryManager users can maintain products and batches, and
            Viewer users can inspect the same data in read-only mode.
          </p>

          <div className="hero-actions">
            <span className="inline-code">Role: {user?.role}</span>
            <span className="inline-code">JWT-backed session</span>
            <span className="inline-code">SQL Server + EF Core</span>
          </div>
        </article>

        <aside className="surface stat-panel">
          <span className="eyebrow">What is ready</span>
          <h3>Operational inventory data now has a home.</h3>
          <p className="muted">Search, validation, soft delete, and responsive management views are in place for the Phase 2 entities.</p>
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
