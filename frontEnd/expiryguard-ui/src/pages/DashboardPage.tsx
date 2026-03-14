import { useEffect, useState } from 'react'
import { getDashboardSummary, getExpiringByCategory, getTopRiskProducts } from '../api/reportsApi'
import { useAuth } from '../auth/AuthContext'
import type { DashboardSummary, ExpiringByCategory, TopRiskProduct } from '../types/reports'

const currencyFormatter = new Intl.NumberFormat('en-US', {
  style: 'currency',
  currency: 'USD',
  maximumFractionDigits: 0,
})

const emptySummary: DashboardSummary = {
  batchesExpiringIn30Days: 0,
  batchesExpiringIn7Days: 0,
  expiredBatches: 0,
  totalStockValueAtRisk: 0,
  totalProducts: 0,
  totalSuppliers: 0,
  monthlyExpirationTrend: [],
}

function toMessage(error: unknown, fallback: string) {
  return error instanceof Error ? error.message : fallback
}

export function DashboardPage() {
  const { token, user } = useAuth()
  const [summary, setSummary] = useState<DashboardSummary>(emptySummary)
  const [expiringByCategory, setExpiringByCategory] = useState<ExpiringByCategory[]>([])
  const [topRiskProducts, setTopRiskProducts] = useState<TopRiskProduct[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!token) {
      return
    }

    let isCancelled = false
    setIsLoading(true)
    setError('')

    void Promise.all([
      getDashboardSummary(token),
      getExpiringByCategory(token),
      getTopRiskProducts(token),
    ])
      .then(([nextSummary, nextCategoryData, nextTopRiskProducts]) => {
        if (isCancelled) {
          return
        }

        setSummary(nextSummary)
        setExpiringByCategory(nextCategoryData)
        setTopRiskProducts(nextTopRiskProducts)
      })
      .catch((loadError) => {
        if (!isCancelled) {
          setError(toMessage(loadError, 'Unable to load dashboard reporting.'))
          setSummary(emptySummary)
          setExpiringByCategory([])
          setTopRiskProducts([])
        }
      })
      .finally(() => {
        if (!isCancelled) {
          setIsLoading(false)
        }
      })

    return () => {
      isCancelled = true
    }
  }, [token])

  const dashboardStats = [
    {
      label: 'Batches expiring in 30 days',
      value: summary.batchesExpiringIn30Days.toString(),
      caption: 'Batches entering the 30-day risk window.',
    },
    {
      label: 'Batches expiring in 7 days',
      value: summary.batchesExpiringIn7Days.toString(),
      caption: 'Immediate attention required this week.',
    },
    {
      label: 'Expired batches',
      value: summary.expiredBatches.toString(),
      caption: 'Inventory already past expiration.',
    },
    {
      label: 'Total stock value at risk',
      value: currencyFormatter.format(summary.totalStockValueAtRisk),
      caption: 'Expired plus next-30-day exposure.',
    },
    {
      label: 'Total products',
      value: summary.totalProducts.toString(),
      caption: 'Active catalog entries in the workspace.',
    },
    {
      label: 'Total suppliers',
      value: summary.totalSuppliers.toString(),
      caption: 'Supplier records currently linked to inventory.',
    },
  ]

  const maxCategoryProducts = Math.max(...expiringByCategory.map((item) => item.productCount), 1)
  const maxTrendCount = Math.max(...summary.monthlyExpirationTrend.map((item) => item.batchCount), 1)
  const maxRiskValue = Math.max(...topRiskProducts.map((item) => item.valueAtRisk), 1)

  return (
    <>
      <header className="topbar">
        <div>
          <span className="eyebrow">Operations dashboard</span>
          <h2 className="page-title">Welcome back, {user?.displayName.split(' ')[0]}.</h2>
          <p className="page-copy">
            Keep a pulse on inventory exposure, upcoming expirations, and the products creating the highest risk across the catalog.
          </p>
        </div>

        <div className="status-chip">
          <span className="status-dot" aria-hidden="true" />
          {isLoading ? 'Refreshing metrics' : 'Live reporting'}
        </div>
      </header>

      {error ? <div className="error-banner dashboard-error">{error}</div> : null}

      <section className="panel-grid">
        <article className="surface hero-panel">
          <span className="eyebrow">At-a-glance</span>
          <h3>ExpiryGuard highlights the inventory most likely to create operational and financial drag.</h3>
          <p className="page-copy">
            Use the cards and charts below to spot short-horizon expirations, categories building risk, and the specific products with the highest value at risk.
          </p>

          <div className="hero-actions">
            <span className="inline-code">Role: {user?.role}</span>
            <span className="inline-code">SQL reporting</span>
            <span className="inline-code">30-day risk horizon</span>
          </div>
        </article>

        <aside className="surface stat-panel dashboard-note-panel">
          <span className="eyebrow">Current focus</span>
          <h3>Short-horizon expirations should drive the day.</h3>
          <p className="muted">
            The dashboard separates 30-day exposure, 7-day urgency, and already expired stock so teams can prioritize action instead of scanning raw batch data.
          </p>
        </aside>

        <div className="dashboard-kpi-grid">
          {dashboardStats.map((item) => (
            <article key={item.label} className="stat-card dashboard-kpi-card">
              <div className="stat-label">{item.label}</div>
              <div className="stat-value">{item.value}</div>
              <p className="stat-caption">{item.caption}</p>
            </article>
          ))}
        </div>

        <article className="surface dashboard-chart-panel category-chart-panel">
          <div className="surface-header">
            <div>
              <span className="eyebrow">Chart</span>
              <h3>Expiring products by category</h3>
              <p className="surface-copy">Distinct products with at-risk batches in the next 30 days or already expired.</p>
            </div>
          </div>

          <div className="chart-list">
            {!isLoading && expiringByCategory.length === 0 ? (
              <div className="empty-state">No at-risk categories are available right now.</div>
            ) : null}

            {expiringByCategory.map((item) => (
              <div key={item.category} className="chart-row">
                <div className="chart-row-header">
                  <span className="chart-label">{item.category}</span>
                  <span className="chart-meta">{item.productCount} products</span>
                </div>
                <div className="chart-track">
                  <div
                    className="chart-fill category"
                    style={{ width: `${(item.productCount / maxCategoryProducts) * 100}%` }}
                  />
                </div>
                <div className="chart-row-footer">
                  <span>{item.batchCount} batches</span>
                  <span>{currencyFormatter.format(item.valueAtRisk)} at risk</span>
                </div>
              </div>
            ))}
          </div>
        </article>

        <article className="surface dashboard-chart-panel trend-chart-panel">
          <div className="surface-header">
            <div>
              <span className="eyebrow">Chart</span>
              <h3>Monthly expiration trend</h3>
              <p className="surface-copy">Projected expirations across the next six calendar months.</p>
            </div>
          </div>

          <div className="trend-chart">
            {!isLoading && summary.monthlyExpirationTrend.length === 0 ? (
              <div className="empty-state">Trend data will appear when batches are available.</div>
            ) : null}

            {summary.monthlyExpirationTrend.map((item) => (
              <div key={item.monthLabel} className="trend-column">
                <div className="trend-bar-shell">
                  <div
                    className="trend-bar"
                    style={{ height: `${Math.max((item.batchCount / maxTrendCount) * 100, item.batchCount > 0 ? 12 : 0)}%` }}
                  />
                </div>
                <div className="trend-value">{item.batchCount}</div>
                <div className="trend-label">{item.monthLabel}</div>
              </div>
            ))}
          </div>
        </article>

        <article className="surface dashboard-chart-panel risk-chart-panel">
          <div className="surface-header">
            <div>
              <span className="eyebrow">Chart</span>
              <h3>Top products at risk</h3>
              <p className="surface-copy">Products carrying the highest near-term and expired stock exposure.</p>
            </div>
          </div>

          <div className="risk-list">
            {!isLoading && topRiskProducts.length === 0 ? (
              <div className="empty-state">Top-risk products will appear when batches enter the risk window.</div>
            ) : null}

            {topRiskProducts.map((item) => (
              <div key={item.productId} className="risk-row">
                <div className="risk-row-header">
                  <div>
                    <div className="risk-product-name">{item.productName}</div>
                    <div className="risk-product-meta">{item.category}</div>
                  </div>
                  <div className="risk-product-value">{currencyFormatter.format(item.valueAtRisk)}</div>
                </div>
                <div className="chart-track">
                  <div
                    className="chart-fill risk"
                    style={{ width: `${(item.valueAtRisk / maxRiskValue) * 100}%` }}
                  />
                </div>
                <div className="chart-row-footer">
                  <span>{item.batchCount} batches</span>
                  <span>{item.quantityAtRisk} units at risk</span>
                </div>
              </div>
            ))}
          </div>
        </article>
      </section>
    </>
  )
}
