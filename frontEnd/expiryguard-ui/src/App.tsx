import { Navigate, Route, Routes } from 'react-router-dom'
import './App.css'
import { useAuth } from './auth/AuthContext'
import { GuestRoute } from './components/GuestRoute'
import { ProtectedRoute } from './components/ProtectedRoute'
import { AppShell } from './layout/AppShell'
import { AlertsPage } from './pages/AlertsPage'
import { BatchesPage } from './pages/BatchesPage'
import { DashboardPage } from './pages/DashboardPage'
import { LoginPage } from './pages/LoginPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { ProductsPage } from './pages/ProductsPage'
import { SuppliersPage } from './pages/SuppliersPage'
import { PlaceholderPage } from './pages/PlaceholderPage'

function App() {
  const { user } = useAuth()

  return (
    <Routes>
      <Route
        path="/login"
        element={
          <GuestRoute>
            <LoginPage />
          </GuestRoute>
        }
      />
      <Route
        path="/"
        element={
          <ProtectedRoute>
            <AppShell />
          </ProtectedRoute>
        }
      >
        <Route index element={<DashboardPage />} />
        <Route path="products" element={<ProductsPage />} />
        <Route path="suppliers" element={<SuppliersPage />} />
        <Route path="batches" element={<BatchesPage />} />
        <Route path="alerts" element={<AlertsPage />} />
        <Route
          path="reports"
          element={
            <PlaceholderPage
              title="Reports"
              eyebrow="Insights"
              description="Reporting datasets and export workflows are intentionally out of scope for Phase 1, but the route and layout are already in place."
            />
          }
        />
      </Route>
      <Route
        path="/403"
        element={
          <NotFoundPage
            title="Access denied"
            message={`Your ${user?.role ?? 'current'} role does not have permission to open that page.`}
          />
        }
      />
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

export default App
