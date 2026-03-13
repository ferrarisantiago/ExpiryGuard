import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import type { UserRole } from '../types/auth'

type NavItem = {
  to: string
  label: string
  badge: string
  roles?: UserRole[]
}

const navItems: NavItem[] = [
  { to: '/', label: 'Dashboard', badge: 'Core' },
  { to: '/products', label: 'Products', badge: 'Live' },
  { to: '/suppliers', label: 'Suppliers', badge: 'Live' },
  { to: '/batches', label: 'Batches', badge: 'Live' },
  { to: '/alerts', label: 'Alerts', badge: 'Live' },
  { to: '/reports', label: 'Reports', badge: 'View' },
]

function canAccess(role: UserRole, item: NavItem) {
  return !item.roles || item.roles.includes(role)
}

export function AppShell() {
  const { logout, user } = useAuth()

  if (!user) {
    return null
  }

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-mark">EG</div>
          <h1>ExpiryGuard</h1>
          <p>Role-aware inventory workspace for product setup, batch traceability, alerts, and reporting.</p>
        </div>

        <section className="user-card" aria-label="Current signed in user">
          <div className="user-label">Signed in as</div>
          <div className="user-name">{user.displayName}</div>
          <div className="user-email">{user.email}</div>
          <div className="role-pill">{user.role}</div>
        </section>

        <nav className="nav-list" aria-label="Primary navigation">
          {navItems.filter((item) => canAccess(user.role, item)).map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.to === '/'}
              className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}
            >
              <span>{item.label}</span>
              <span className="nav-badge">{item.badge}</span>
            </NavLink>
          ))}
        </nav>

        <div className="sidebar-footer">
          <button type="button" className="button-ghost logout-button" onClick={logout}>
            Sign out
          </button>
        </div>
      </aside>

      <main className="content-pane">
        <div className="content-scroll">
          <Outlet />
        </div>
      </main>
    </div>
  )
}
