import type { DashboardSummary, ExpiringByCategory, TopRiskProduct } from '../types/reports'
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

export function getDashboardSummary(token: string) {
  return requestJson<DashboardSummary>('/api/reports/dashboard-summary', token)
}

export function getExpiringByCategory(token: string) {
  return requestJson<ExpiringByCategory[]>('/api/reports/expiring-by-category', token)
}

export function getTopRiskProducts(token: string) {
  return requestJson<TopRiskProduct[]>('/api/reports/top-risk-products', token)
}
