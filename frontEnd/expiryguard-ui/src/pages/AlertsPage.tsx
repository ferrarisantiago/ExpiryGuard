import { useEffect, useState } from 'react'
import { getAlertSummary, listAlerts, listExpiredAlerts, listExpiringSoonAlerts } from '../api/inventoryApi'
import { useAuth } from '../auth/AuthContext'
import type { AlertSummary, AlertType, InventoryAlert } from '../types/inventory'

type AlertFilter = 'all' | 'expiring-soon' | 'expired'

const currencyFormatter = new Intl.NumberFormat('en-US', {
  style: 'currency',
  currency: 'USD',
})

const dateFormatter = new Intl.DateTimeFormat(undefined, {
  dateStyle: 'medium',
})

const filterLabels: Record<AlertFilter, string> = {
  all: 'All statuses',
  'expiring-soon': 'Expiring soon',
  expired: 'Expired only',
}

const emptySummary: AlertSummary = {
  totalCount: 0,
  normalCount: 0,
  warningCount: 0,
  criticalCount: 0,
  expiredCount: 0,
  totalValueAtRisk: 0,
  expiringSoonValueAtRisk: 0,
  expiredValueAtRisk: 0,
}

function toMessage(error: unknown, fallback: string) {
  return error instanceof Error ? error.message : fallback
}

function formatDate(value: string) {
  const parsed = new Date(`${value}T00:00:00`)
  return Number.isNaN(parsed.getTime()) ? value : dateFormatter.format(parsed)
}

function formatDaysRemaining(value: number) {
  if (value < 0) {
    return `${Math.abs(value)} days overdue`
  }

  if (value === 0) {
    return 'Expires today'
  }

  if (value === 1) {
    return '1 day remaining'
  }

  return `${value} days remaining`
}

function badgeClass(alertType: AlertType) {
  return `alert-badge ${alertType.toLowerCase()}`
}

async function loadAlertsByFilter(token: string, filter: AlertFilter) {
  if (filter === 'expiring-soon') {
    return listExpiringSoonAlerts(token)
  }

  if (filter === 'expired') {
    return listExpiredAlerts(token)
  }

  return listAlerts(token)
}

export function AlertsPage() {
  const { token } = useAuth()
  const [alerts, setAlerts] = useState<InventoryAlert[]>([])
  const [summary, setSummary] = useState<AlertSummary>(emptySummary)
  const [filter, setFilter] = useState<AlertFilter>('all')
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!token) {
      return
    }

    let isCancelled = false
    setIsLoading(true)
    setError('')

    void Promise.all([loadAlertsByFilter(token, filter), getAlertSummary(token)])
      .then(([nextAlerts, nextSummary]) => {
        if (isCancelled) {
          return
        }

        setAlerts(nextAlerts)
        setSummary(nextSummary)
      })
      .catch((loadError) => {
        if (!isCancelled) {
          setError(toMessage(loadError, 'Unable to load alerts.'))
          setAlerts([])
          setSummary(emptySummary)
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
  }, [filter, token])

  const cards = [
    { label: 'Normal', value: summary.normalCount, tone: 'normal' },
    { label: 'Warning', value: summary.warningCount, tone: 'warning' },
    { label: 'Critical', value: summary.criticalCount, tone: 'critical' },
    { label: 'Expired', value: summary.expiredCount, tone: 'expired' },
  ]

  return (
    <>
      <header className="topbar">
        <div>
          <span className="eyebrow">Monitoring</span>
          <h2 className="page-title">Expiration alerts</h2>
          <p className="page-copy">
            Track batches approaching expiry, quantify inventory value at risk, and focus attention where intervention is needed most.
          </p>
        </div>

        <div className="status-chip">
          <span className="status-dot" aria-hidden="true" />
          {filterLabels[filter]}
        </div>
      </header>

      <section className="alerts-summary-grid">
        {cards.map((card) => (
          <article key={card.label} className={`stat-card alert-stat ${card.tone}`}>
            <div className="stat-label">{card.label}</div>
            <div className="stat-value">{card.value}</div>
            <p className="stat-caption">Batches currently in {card.label.toLowerCase()} status.</p>
          </article>
        ))}
      </section>

      <section className="panel-grid">
        <article className="surface hero-panel">
          <span className="eyebrow">Risk snapshot</span>
          <h3>Value at risk is concentrated in the batches closest to expiry.</h3>
          <p className="page-copy">
            Total monitored value at risk: <strong>{currencyFormatter.format(summary.totalValueAtRisk)}</strong>. Expiring-soon
            batches account for <strong>{currencyFormatter.format(summary.expiringSoonValueAtRisk)}</strong>, while already
            expired batches account for <strong>{currencyFormatter.format(summary.expiredValueAtRisk)}</strong>.
          </p>
        </article>

        <aside className="surface stat-panel">
          <span className="eyebrow">Filters</span>
          <h3>Focus the queue</h3>
          <div className="filter-row" role="tablist" aria-label="Alert filters">
            <button
              type="button"
              className={`button-secondary filter-button${filter === 'all' ? ' active' : ''}`}
              onClick={() => setFilter('all')}
            >
              All
            </button>
            <button
              type="button"
              className={`button-secondary filter-button${filter === 'expiring-soon' ? ' active' : ''}`}
              onClick={() => setFilter('expiring-soon')}
            >
              Expiring soon
            </button>
            <button
              type="button"
              className={`button-secondary filter-button${filter === 'expired' ? ' active' : ''}`}
              onClick={() => setFilter('expired')}
            >
              Expired
            </button>
          </div>
        </aside>

        <article className="surface alerts-table-panel">
          {error ? <div className="error-banner">{error}</div> : null}

          <div className="surface-header">
            <div>
              <h3>Alert queue</h3>
              <p className="surface-copy">Every batch is classified as Normal, Warning, Critical, or Expired.</p>
            </div>
            <span className="inline-code">{alerts.length} shown</span>
          </div>

          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Status</th>
                  <th>Product</th>
                  <th>Batch number</th>
                  <th>Expiration date</th>
                  <th>Days remaining</th>
                  <th>Quantity</th>
                  <th>Value at risk</th>
                </tr>
              </thead>
              <tbody>
                {!isLoading && alerts.length === 0 ? (
                  <tr>
                    <td colSpan={7}>
                      <div className="empty-state">No batches match the selected alert filter.</div>
                    </td>
                  </tr>
                ) : null}

                {alerts.map((alert) => (
                  <tr key={alert.id}>
                    <td data-label="Status">
                      <span className={badgeClass(alert.alertType)}>{alert.alertType}</span>
                    </td>
                    <td data-label="Product">{alert.product}</td>
                    <td data-label="Batch number">{alert.batchNumber}</td>
                    <td data-label="Expiration date">{formatDate(alert.expirationDate)}</td>
                    <td data-label="Days remaining">{formatDaysRemaining(alert.daysRemaining)}</td>
                    <td data-label="Quantity">
                      <span className="table-pill">{alert.quantity}</span>
                    </td>
                    <td data-label="Value at risk">{currencyFormatter.format(alert.valueAtRisk)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </article>
      </section>
    </>
  )
}
