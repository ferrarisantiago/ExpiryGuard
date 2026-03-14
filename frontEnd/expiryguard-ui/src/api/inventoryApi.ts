import type {
  AlertSummary,
  InventoryAlert,
  Batch,
  BatchPayload,
  FifoRecommendation,
  StockAdjustmentPayload,
  StockDiscardPayload,
  StockMovement,
  Product,
  ProductPayload,
  Supplier,
  SupplierPayload,
  ValidationErrors,
} from '../types/inventory'

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL as string | undefined)?.replace(/\/$/, '') ?? ''

type RequestOptions = {
  token: string
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
}

type ErrorBody = {
  title?: string
  message?: string
  errors?: ValidationErrors
}

export class ApiError extends Error {
  fieldErrors: ValidationErrors
  status: number

  constructor(message: string, status: number, fieldErrors: ValidationErrors = {}) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

async function requestJson<T>(path: string, options: RequestOptions): Promise<T> {
  const response = await fetch(`${apiBaseUrl}${path}`, {
    method: options.method ?? 'GET',
    headers: {
      Authorization: `Bearer ${options.token}`,
      ...(options.body ? { 'Content-Type': 'application/json' } : {}),
    },
    body: options.body ? JSON.stringify(options.body) : undefined,
  })

  const body = (await response.json().catch(() => null)) as ErrorBody | T | null

  if (!response.ok) {
    const errorBody = body as ErrorBody | null
    throw new ApiError(
      errorBody?.message ?? errorBody?.title ?? 'Request failed.',
      response.status,
      errorBody?.errors ?? {},
    )
  }

  return body as T
}

async function requestVoid(path: string, options: RequestOptions): Promise<void> {
  const response = await fetch(`${apiBaseUrl}${path}`, {
    method: options.method ?? 'DELETE',
    headers: {
      Authorization: `Bearer ${options.token}`,
    },
  })

  const body = (await response.json().catch(() => null)) as ErrorBody | null

  if (!response.ok) {
    throw new ApiError(body?.message ?? body?.title ?? 'Request failed.', response.status, body?.errors ?? {})
  }
}

function withSearch(path: string, search: string) {
  const value = search.trim()

  if (!value) {
    return path
  }

  return `${path}?search=${encodeURIComponent(value)}`
}

export function listSuppliers(token: string, search = '') {
  return requestJson<Supplier[]>(withSearch('/api/suppliers', search), { token })
}

export function createSupplier(token: string, payload: SupplierPayload) {
  return requestJson<Supplier>('/api/suppliers', {
    token,
    method: 'POST',
    body: payload,
  })
}

export function updateSupplier(token: string, supplierId: string, payload: SupplierPayload) {
  return requestJson<Supplier>(`/api/suppliers/${supplierId}`, {
    token,
    method: 'PUT',
    body: payload,
  })
}

export function deleteSupplier(token: string, supplierId: string) {
  return requestVoid(`/api/suppliers/${supplierId}`, {
    token,
    method: 'DELETE',
  })
}

export function listProducts(token: string, search = '') {
  return requestJson<Product[]>(withSearch('/api/products', search), { token })
}

export function createProduct(token: string, payload: ProductPayload) {
  return requestJson<Product>('/api/products', {
    token,
    method: 'POST',
    body: payload,
  })
}

export function updateProduct(token: string, productId: string, payload: ProductPayload) {
  return requestJson<Product>(`/api/products/${productId}`, {
    token,
    method: 'PUT',
    body: payload,
  })
}

export function getProductFifoRecommendation(token: string, productId: string) {
  return requestJson<FifoRecommendation>(`/api/products/${productId}/fifo-recommendation`, { token })
}

export function deleteProduct(token: string, productId: string) {
  return requestVoid(`/api/products/${productId}`, {
    token,
    method: 'DELETE',
  })
}

export function listBatches(token: string, search = '') {
  return requestJson<Batch[]>(withSearch('/api/batches', search), { token })
}

export function getBatch(token: string, batchId: string) {
  return requestJson<Batch>(`/api/batches/${batchId}`, { token })
}

export function createBatch(token: string, payload: BatchPayload) {
  return requestJson<Batch>('/api/batches', {
    token,
    method: 'POST',
    body: payload,
  })
}

export function updateBatch(token: string, batchId: string, payload: BatchPayload) {
  return requestJson<Batch>(`/api/batches/${batchId}`, {
    token,
    method: 'PUT',
    body: payload,
  })
}

export function deleteBatch(token: string, batchId: string) {
  return requestVoid(`/api/batches/${batchId}`, {
    token,
    method: 'DELETE',
  })
}

export function listBatchMovements(token: string, batchId: string) {
  return requestJson<StockMovement[]>(`/api/batches/${batchId}/movements`, { token })
}

export function adjustBatchStock(token: string, batchId: string, payload: StockAdjustmentPayload) {
  return requestJson<Batch>(`/api/batches/${batchId}/adjust-stock`, {
    token,
    method: 'POST',
    body: payload,
  })
}

export function discardBatchStock(token: string, batchId: string, payload: StockDiscardPayload) {
  return requestJson<Batch>(`/api/batches/${batchId}/discard`, {
    token,
    method: 'POST',
    body: payload,
  })
}

export function listAlerts(token: string) {
  return requestJson<InventoryAlert[]>('/api/alerts', { token })
}

export function listExpiringSoonAlerts(token: string) {
  return requestJson<InventoryAlert[]>('/api/alerts/expiring-soon', { token })
}

export function listExpiredAlerts(token: string) {
  return requestJson<InventoryAlert[]>('/api/alerts/expired', { token })
}

export function getAlertSummary(token: string) {
  return requestJson<AlertSummary>('/api/alerts/summary', { token })
}
