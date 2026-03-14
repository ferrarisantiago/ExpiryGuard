import { useEffect, useMemo, useState } from 'react'
import {
  exportExpiredStockCsv,
  exportExpiringSoonCsv,
  exportSupplierExposureCsv,
  exportValueAtRiskCsv,
  getExpiredStockReport,
  getExpiringSoonReport,
  getSupplierExposureReport,
  getValueAtRiskReport,
} from '../api/reportsApi'
import { listProducts, listSuppliers } from '../api/inventoryApi'
import { useAuth } from '../auth/AuthContext'
import type { Product, Supplier } from '../types/inventory'
import type {
  ExpiredStockReportRow,
  ExpiringSoonReportRow,
  ReportFilters,
  ReportTimeframe,
  SupplierExposureReportRow,
  ValueAtRiskReportRow,
} from '../types/reports'

type ReportTab = 'expiringSoon' | 'expiredStock' | 'valueAtRisk' | 'supplierExposure'

type FilterState = {
  timeframe: ReportTimeframe
  startDate: string
  endDate: string
  category: string
  supplierId: string
}

type ReportRows =
  | ExpiringSoonReportRow[]
  | ExpiredStockReportRow[]
  | ValueAtRiskReportRow[]
  | SupplierExposureReportRow[]

const currencyFormatter = new Intl.NumberFormat('en-US', {
  style: 'currency',
  currency: 'USD',
})

const dateFormatter = new Intl.DateTimeFormat(undefined, {
  dateStyle: 'medium',
})

const tabMeta: Record<ReportTab, { label: string; eyebrow: string; description: string }> = {
  expiringSoon: {
    label: 'Expiring Soon Report',
    eyebrow: 'Forward-looking',
    description: 'Focus on batches entering the selected expiration window before they turn into write-offs.',
  },
  expiredStock: {
    label: 'Expired Stock Report',
    eyebrow: 'Past due',
    description: 'Review stock that has already expired and narrow the view by category, supplier, or date window.',
  },
  valueAtRisk: {
    label: 'Value at Risk Report',
    eyebrow: 'Financial exposure',
    description: 'Quantify the inventory value currently exposed across expired and near-term expiring batches.',
  },
  supplierExposure: {
    label: 'Supplier Exposure Report',
    eyebrow: 'Partner exposure',
    description: 'See which suppliers are carrying the most at-risk inventory so interventions can be prioritized.',
  },
}

const emptyFilters: FilterState = {
  timeframe: 'next30',
  startDate: '',
  endDate: '',
  category: '',
  supplierId: '',
}

function toMessage(error: unknown, fallback: string) {
  return error instanceof Error ? error.message : fallback
}

function formatDate(value: string | null) {
  if (!value) {
    return 'N/A'
  }

  const parsed = new Date(`${value}T00:00:00`)
  return Number.isNaN(parsed.getTime()) ? value : dateFormatter.format(parsed)
}

function formatDaysRemaining(value: number) {
  if (value < 0) {
    return `${Math.abs(value)} overdue`
  }

  if (value === 0) {
    return 'Today'
  }

  return `${value} days`
}

function normalizeFilters(filters: FilterState): ReportFilters {
  return {
    timeframe: filters.timeframe,
    ...(filters.timeframe === 'custom' && filters.startDate ? { startDate: filters.startDate } : {}),
    ...(filters.timeframe === 'custom' && filters.endDate ? { endDate: filters.endDate } : {}),
    ...(filters.category ? { category: filters.category } : {}),
    ...(filters.supplierId ? { supplierId: filters.supplierId } : {}),
  }
}

function isValueAtRiskRow(row: ReportRows[number]): row is ValueAtRiskReportRow {
  return 'alertType' in row
}

export function ReportsPage() {
  const { token } = useAuth()
  const [tab, setTab] = useState<ReportTab>('expiringSoon')
  const [filters, setFilters] = useState<FilterState>(emptyFilters)
  const [products, setProducts] = useState<Product[]>([])
  const [suppliers, setSuppliers] = useState<Supplier[]>([])
  const [rows, setRows] = useState<ReportRows>([])
  const [isLoading, setIsLoading] = useState(true)
  const [isExporting, setIsExporting] = useState(false)
  const [error, setError] = useState('')

  const categories = useMemo(
    () =>
      [...new Set(products.map((product) => product.category.trim()).filter(Boolean))]
        .sort((left, right) => left.localeCompare(right)),
    [products],
  )

  useEffect(() => {
    if (!token) {
      return
    }

    let isCancelled = false

    void Promise.all([listProducts(token), listSuppliers(token)])
      .then(([nextProducts, nextSuppliers]) => {
        if (!isCancelled) {
          setProducts(nextProducts)
          setSuppliers(nextSuppliers)
        }
      })
      .catch((loadError) => {
        if (!isCancelled) {
          setError(toMessage(loadError, 'Unable to load report filters.'))
        }
      })

    return () => {
      isCancelled = true
    }
  }, [token])

  useEffect(() => {
    if (!token) {
      return
    }

    if (filters.timeframe === 'custom' && (!filters.startDate || !filters.endDate)) {
      return
    }

    let isCancelled = false
    setIsLoading(true)
    setError('')

    const normalizedFilters = normalizeFilters(filters)

    const request =
      tab === 'expiringSoon'
        ? getExpiringSoonReport(token, normalizedFilters)
        : tab === 'expiredStock'
          ? getExpiredStockReport(token, normalizedFilters)
          : tab === 'valueAtRisk'
            ? getValueAtRiskReport(token, normalizedFilters)
            : getSupplierExposureReport(token, normalizedFilters)

    void request
      .then((nextRows) => {
        if (!isCancelled) {
          setRows(nextRows)
        }
      })
      .catch((loadError) => {
        if (!isCancelled) {
          setRows([])
          setError(toMessage(loadError, 'Unable to load report data.'))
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
  }, [filters, tab, token])

  async function handleExport() {
    if (!token) {
      return
    }

    setIsExporting(true)
    setError('')

    try {
      const normalizedFilters = normalizeFilters(filters)

      if (tab === 'expiringSoon') {
        await exportExpiringSoonCsv(token, normalizedFilters)
      } else if (tab === 'expiredStock') {
        await exportExpiredStockCsv(token, normalizedFilters)
      } else if (tab === 'valueAtRisk') {
        await exportValueAtRiskCsv(token, normalizedFilters)
      } else {
        await exportSupplierExposureCsv(token, normalizedFilters)
      }
    } catch (exportError) {
      setError(toMessage(exportError, 'Unable to export CSV.'))
    } finally {
      setIsExporting(false)
    }
  }

  const currentMeta = tabMeta[tab]
  const selectedRows = rows
  const supplierExposureRows = (tab === 'supplierExposure' ? selectedRows : []) as SupplierExposureReportRow[]
  const batchReportRows =
    tab === 'supplierExposure'
      ? []
      : (selectedRows as Array<ExpiringSoonReportRow | ExpiredStockReportRow | ValueAtRiskReportRow>)

  const summaryCards =
    tab === 'supplierExposure'
      ? [
          {
            label: 'Suppliers shown',
            value: selectedRows.length.toString(),
            caption: 'Suppliers with at-risk inventory in the selected filter window.',
          },
          {
            label: 'Batches exposed',
            value: selectedRows.reduce((sum, row) => sum + ('batchCount' in row ? row.batchCount : 0), 0).toString(),
            caption: 'Batches aggregated into supplier exposure.',
          },
          {
            label: 'Value at risk',
            value: currencyFormatter.format(selectedRows.reduce((sum, row) => sum + ('valueAtRisk' in row ? row.valueAtRisk : 0), 0)),
            caption: 'Total supplier-linked exposure for this report view.',
          },
        ]
      : [
          {
            label: 'Rows shown',
            value: selectedRows.length.toString(),
            caption: 'Records currently matching the selected report filters.',
          },
          {
            label: 'Units in scope',
            value: selectedRows.reduce((sum, row) => sum + ('quantity' in row ? row.quantity : 0), 0).toString(),
            caption: 'Batch quantity represented in the current result set.',
          },
          {
            label: tab === 'valueAtRisk' ? 'Value at risk' : 'Stock value',
            value: currencyFormatter.format(
              selectedRows.reduce(
                (sum, row) =>
                  sum
                  + ('valueAtRisk' in row
                    ? row.valueAtRisk
                    : 'stockValue' in row
                      ? row.stockValue
                      : 0),
                0,
              ),
            ),
            caption: tab === 'valueAtRisk' ? 'Exposure value across the selected batches.' : 'Total stock value represented in this report.',
          },
        ]

  return (
    <>
      <header className="topbar">
        <div>
          <span className="eyebrow">Insights</span>
          <h2 className="page-title">Advanced reports</h2>
          <p className="page-copy">
            Switch between operational and financial reporting views, apply shared filters, and export any result set to CSV.
          </p>
        </div>

        <div className="status-chip">
          <span className="status-dot" aria-hidden="true" />
          {currentMeta.label}
        </div>
      </header>

      {error ? <div className="error-banner dashboard-error">{error}</div> : null}

      <section className="panel-grid">
        <article className="surface hero-panel">
          <span className="eyebrow">{currentMeta.eyebrow}</span>
          <h3>{currentMeta.label}</h3>
          <p className="page-copy">{currentMeta.description}</p>
        </article>

        <aside className="surface stat-panel reports-tabs-panel">
          <span className="eyebrow">Reports</span>
          <h3>Choose a reporting view</h3>
          <div className="filter-row" role="tablist" aria-label="Reports">
            {Object.entries(tabMeta).map(([key, meta]) => (
              <button
                key={key}
                type="button"
                className={`button-secondary filter-button${tab === key ? ' active' : ''}`}
                onClick={() => setTab(key as ReportTab)}
              >
                {meta.label.replace(' Report', '')}
              </button>
            ))}
          </div>
        </aside>

        <article className="surface reports-filters-panel">
          <div className="surface-header">
            <div>
              <span className="eyebrow">Filters</span>
              <h3>Shape the report window</h3>
              <p className="surface-copy">Apply the same timeframe, category, and supplier filters across every report.</p>
            </div>
            <button type="button" className="button-primary" onClick={handleExport} disabled={isExporting || isLoading}>
              {isExporting ? 'Exporting...' : 'Export CSV'}
            </button>
          </div>

          <div className="reports-filters-grid">
            <div className="field">
              <label htmlFor="report-timeframe">Timeframe</label>
              <select
                id="report-timeframe"
                value={filters.timeframe}
                onChange={(event) => setFilters((current) => ({ ...current, timeframe: event.target.value as ReportTimeframe }))}
              >
                <option value="next7">Next 7 days</option>
                <option value="next30">Next 30 days</option>
                <option value="custom">Custom range</option>
              </select>
            </div>

            <div className="field">
              <label htmlFor="report-category">Category</label>
              <select
                id="report-category"
                value={filters.category}
                onChange={(event) => setFilters((current) => ({ ...current, category: event.target.value }))}
              >
                <option value="">All categories</option>
                {categories.map((category) => (
                  <option key={category} value={category}>
                    {category}
                  </option>
                ))}
              </select>
            </div>

            <div className="field">
              <label htmlFor="report-supplier">Supplier</label>
              <select
                id="report-supplier"
                value={filters.supplierId}
                onChange={(event) => setFilters((current) => ({ ...current, supplierId: event.target.value }))}
              >
                <option value="">All suppliers</option>
                {suppliers.map((supplier) => (
                  <option key={supplier.id} value={supplier.id}>
                    {supplier.name}
                  </option>
                ))}
              </select>
            </div>

            {filters.timeframe === 'custom' ? (
              <>
                <div className="field">
                  <label htmlFor="report-start-date">Start date</label>
                  <input
                    id="report-start-date"
                    type="date"
                    value={filters.startDate}
                    onChange={(event) => setFilters((current) => ({ ...current, startDate: event.target.value }))}
                  />
                </div>

                <div className="field">
                  <label htmlFor="report-end-date">End date</label>
                  <input
                    id="report-end-date"
                    type="date"
                    value={filters.endDate}
                    onChange={(event) => setFilters((current) => ({ ...current, endDate: event.target.value }))}
                  />
                </div>
              </>
            ) : null}
          </div>
        </article>

        <div className="dashboard-kpi-grid">
          {summaryCards.map((item) => (
            <article key={item.label} className="stat-card dashboard-kpi-card">
              <div className="stat-label">{item.label}</div>
              <div className="stat-value">{item.value}</div>
              <p className="stat-caption">{item.caption}</p>
            </article>
          ))}
        </div>

        <article className="surface reports-table-panel">
          <div className="surface-header">
            <div>
              <h3>{currentMeta.label}</h3>
              <p className="surface-copy">Filtered results update as soon as the selected report window changes.</p>
            </div>
            <span className="inline-code">{selectedRows.length} rows</span>
          </div>

          <div className="table-wrap">
            <table className="data-table">
              <thead>
                {tab === 'supplierExposure' ? (
                  <tr>
                    <th>Supplier</th>
                    <th>Products</th>
                    <th>Batches</th>
                    <th>Quantity at risk</th>
                    <th>Value at risk</th>
                    <th>Earliest expiration</th>
                  </tr>
                ) : (
                  <tr>
                    {tab === 'valueAtRisk' ? <th>Status</th> : null}
                    <th>Product</th>
                    <th>Category</th>
                    <th>Supplier</th>
                    <th>Batch number</th>
                    <th>Expiration date</th>
                    <th>{tab === 'expiredStock' ? 'Days expired' : 'Days remaining'}</th>
                    <th>Quantity</th>
                    <th>Unit cost</th>
                    <th>{tab === 'valueAtRisk' ? 'Value at risk' : 'Stock value'}</th>
                  </tr>
                )}
              </thead>
              <tbody>
                {!isLoading && selectedRows.length === 0 ? (
                  <tr>
                    <td colSpan={tab === 'supplierExposure' ? 6 : tab === 'valueAtRisk' ? 10 : 9}>
                      <div className="empty-state">No rows match the active report filters.</div>
                    </td>
                  </tr>
                ) : null}

                {tab === 'supplierExposure'
                  ? supplierExposureRows.map((row) => (
                      <tr key={row.supplierId}>
                        <td data-label="Supplier">{row.supplier}</td>
                        <td data-label="Products">{row.productCount}</td>
                        <td data-label="Batches">{row.batchCount}</td>
                        <td data-label="Quantity at risk">
                          <span className="table-pill">{row.quantityAtRisk}</span>
                        </td>
                        <td data-label="Value at risk">{currencyFormatter.format(row.valueAtRisk)}</td>
                        <td data-label="Earliest expiration">{formatDate(row.earliestExpirationDate)}</td>
                      </tr>
                    ))
                  : batchReportRows.map((row) => {
                      const value = 'valueAtRisk' in row ? row.valueAtRisk : row.stockValue
                      const dayValue = 'daysExpired' in row ? row.daysExpired : row.daysRemaining

                      return (
                        <tr key={row.batchId}>
                          {isValueAtRiskRow(row) ? (
                            <td data-label="Status">
                              <span className={`alert-badge ${row.alertType.toLowerCase()}`}>{row.alertType}</span>
                            </td>
                          ) : null}
                          <td data-label="Product">{row.product}</td>
                          <td data-label="Category">{row.category}</td>
                          <td data-label="Supplier">{row.supplier}</td>
                          <td data-label="Batch number">{row.batchNumber}</td>
                          <td data-label="Expiration date">{formatDate(row.expirationDate)}</td>
                          <td data-label={tab === 'expiredStock' ? 'Days expired' : 'Days remaining'}>
                            {'daysExpired' in row ? row.daysExpired : formatDaysRemaining(dayValue)}
                          </td>
                          <td data-label="Quantity">
                            <span className="table-pill">{row.quantity}</span>
                          </td>
                          <td data-label="Unit cost">{currencyFormatter.format(row.unitCost)}</td>
                          <td data-label={tab === 'valueAtRisk' ? 'Value at risk' : 'Stock value'}>
                            {currencyFormatter.format(value)}
                          </td>
                        </tr>
                      )
                    })}
              </tbody>
            </table>
          </div>
        </article>
      </section>
    </>
  )
}
