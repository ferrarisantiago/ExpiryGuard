import type {
  DashboardSummary,
  ExpiredStockReportRow,
  ExpiringByCategory,
  ExpiringSoonReportRow,
  ReportFilters,
  SupplierExposureReportRow,
  TopRiskProduct,
  ValueAtRiskReportRow,
} from '../types/reports'
import { ApiError } from './inventoryApi'

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL as string | undefined)?.replace(/\/$/, '') ?? ''

type ErrorBody = {
  title?: string
  message?: string
}

async function requestJson<T>(path: string, token: string): Promise<T> {
  const response = await fetch(`${apiBaseUrl}${path}`, {
    headers: {
      Authorization: `Bearer ${token}`,
    },
  })

  const body = (await response.json().catch(() => null)) as ErrorBody | T | null

  if (!response.ok) {
    const errorBody = body as ErrorBody | null
    throw new ApiError(errorBody?.message ?? errorBody?.title ?? 'Request failed.', response.status)
  }

  return body as T
}

async function requestBlob(path: string, token: string): Promise<Blob> {
  const response = await fetch(`${apiBaseUrl}${path}`, {
    headers: {
      Authorization: `Bearer ${token}`,
    },
  })

  if (!response.ok) {
    const body = (await response.json().catch(() => null)) as ErrorBody | null
    throw new ApiError(body?.message ?? body?.title ?? 'Request failed.', response.status)
  }

  return response.blob()
}

function buildFilterQuery(filters: ReportFilters) {
  const searchParams = new URLSearchParams()
  searchParams.set('timeframe', filters.timeframe)

  if (filters.startDate) {
    searchParams.set('startDate', filters.startDate)
  }

  if (filters.endDate) {
    searchParams.set('endDate', filters.endDate)
  }

  if (filters.category) {
    searchParams.set('category', filters.category)
  }

  if (filters.supplierId) {
    searchParams.set('supplierId', filters.supplierId)
  }

  const query = searchParams.toString()
  return query ? `?${query}` : ''
}

async function downloadCsv(path: string, token: string, fileName: string) {
  const blob = await requestBlob(path, token)
  const url = window.URL.createObjectURL(blob)
  const anchor = window.document.createElement('a')
  anchor.href = url
  anchor.download = fileName
  anchor.click()
  window.URL.revokeObjectURL(url)
}

export function getDashboardSummary(token: string) {
  return requestJson<DashboardSummary>('/api/reports/dashboard-summary', token)
}

export function getExpiringByCategory(token: string) {
  return requestJson<ExpiringByCategory[]>('/api/reports/expiring-by-category', token)
}

export function getTopRiskProducts(token: string) {
  return requestJson<TopRiskProduct[]>('/api/reports/top-risk-products', token)
}

export function getExpiringSoonReport(token: string, filters: ReportFilters) {
  return requestJson<ExpiringSoonReportRow[]>(`/api/reports/expiring-soon${buildFilterQuery(filters)}`, token)
}

export function getExpiredStockReport(token: string, filters: ReportFilters) {
  return requestJson<ExpiredStockReportRow[]>(`/api/reports/expired-stock${buildFilterQuery(filters)}`, token)
}

export function getValueAtRiskReport(token: string, filters: ReportFilters) {
  return requestJson<ValueAtRiskReportRow[]>(`/api/reports/value-at-risk${buildFilterQuery(filters)}`, token)
}

export function getSupplierExposureReport(token: string, filters: ReportFilters) {
  return requestJson<SupplierExposureReportRow[]>(`/api/reports/supplier-exposure${buildFilterQuery(filters)}`, token)
}

export function exportExpiringSoonCsv(token: string, filters: ReportFilters) {
  return downloadCsv(`/api/reports/expiring-soon/csv${buildFilterQuery(filters)}`, token, 'expiring-soon-report.csv')
}

export function exportExpiredStockCsv(token: string, filters: ReportFilters) {
  return downloadCsv(`/api/reports/expired-stock/csv${buildFilterQuery(filters)}`, token, 'expired-stock-report.csv')
}

export function exportValueAtRiskCsv(token: string, filters: ReportFilters) {
  return downloadCsv(`/api/reports/value-at-risk/csv${buildFilterQuery(filters)}`, token, 'value-at-risk-report.csv')
}

export function exportSupplierExposureCsv(token: string, filters: ReportFilters) {
  return downloadCsv(`/api/reports/supplier-exposure/csv${buildFilterQuery(filters)}`, token, 'supplier-exposure-report.csv')
}
