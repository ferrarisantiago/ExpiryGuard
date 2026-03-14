import { useDeferredValue, useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  ApiError,
  createBatch,
  deleteBatch,
  getProductFifoRecommendation,
  listBatches,
  listProducts,
  updateBatch,
} from '../api/inventoryApi'
import { useAuth } from '../auth/AuthContext'
import type { Batch, BatchPayload, Product, ValidationErrors } from '../types/inventory'

type BatchFormState = {
  productId: string
  batchNumber: string
  manufactureDate: string
  expirationDate: string
  quantity: string
  unitCost: string
}

const currencyFormatter = new Intl.NumberFormat('en-US', {
  style: 'currency',
  currency: 'USD',
})

const dateFormatter = new Intl.DateTimeFormat(undefined, {
  dateStyle: 'medium',
})

const emptyForm: BatchFormState = {
  productId: '',
  batchNumber: '',
  manufactureDate: '',
  expirationDate: '',
  quantity: '0',
  unitCost: '0.00',
}

function getFieldError(errors: ValidationErrors, key: string) {
  return errors[key]?.[0] ?? ''
}

function toMessage(error: unknown, fallback: string) {
  return error instanceof Error ? error.message : fallback
}

function toPayload(form: BatchFormState): BatchPayload {
  return {
    productId: form.productId,
    batchNumber: form.batchNumber.trim(),
    manufactureDate: form.manufactureDate,
    expirationDate: form.expirationDate,
    quantity: Number(form.quantity),
    unitCost: Number(form.unitCost),
  }
}

function formatDate(value: string) {
  const parsed = new Date(`${value}T00:00:00`)
  return Number.isNaN(parsed.getTime()) ? value : dateFormatter.format(parsed)
}

export function BatchesPage() {
  const navigate = useNavigate()
  const { token, user } = useAuth()
  const canManage = user?.role === 'Admin' || user?.role === 'InventoryManager'
  const [batches, setBatches] = useState<Batch[]>([])
  const [products, setProducts] = useState<Product[]>([])
  const [search, setSearch] = useState('')
  const deferredSearch = useDeferredValue(search)
  const [selectedBatchId, setSelectedBatchId] = useState<string | null>(null)
  const [form, setForm] = useState<BatchFormState>(emptyForm)
  const [fieldErrors, setFieldErrors] = useState<ValidationErrors>({})
  const [loadError, setLoadError] = useState('')
  const [notice, setNotice] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [refreshIndex, setRefreshIndex] = useState(0)
  const [deletingBatchId, setDeletingBatchId] = useState<string | null>(null)
  const [recommendedBatchIdsByProduct, setRecommendedBatchIdsByProduct] = useState<Record<string, string | null>>({})

  useEffect(() => {
    if (!token) {
      return
    }

    let isCancelled = false

    void listProducts(token)
      .then((data) => {
        if (!isCancelled) {
          setProducts(data)
        }
      })
      .catch((error) => {
        if (!isCancelled) {
          setLoadError(toMessage(error, 'Unable to load products.'))
        }
      })

    return () => {
      isCancelled = true
    }
  }, [token, refreshIndex])

  useEffect(() => {
    if (!token) {
      return
    }

    let isCancelled = false
    setIsLoading(true)

    void listBatches(token, deferredSearch)
      .then((data) => {
        if (isCancelled) {
          return
        }

        setBatches(data)

        if (selectedBatchId && !data.some((item) => item.id === selectedBatchId)) {
          clearEditor()
        }
      })
      .catch((error) => {
        if (!isCancelled) {
          setLoadError(toMessage(error, 'Unable to load batches.'))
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
  }, [deferredSearch, refreshIndex, selectedBatchId, token])

  useEffect(() => {
    if (!token) {
      return
    }

    const productIds = [...new Set(batches.map((batch) => batch.productId))]

    if (productIds.length === 0) {
      setRecommendedBatchIdsByProduct({})
      return
    }

    let isCancelled = false

    void Promise.allSettled(productIds.map((productId) => getProductFifoRecommendation(token, productId)))
      .then((results) => {
        if (isCancelled) {
          return
        }

        const nextRecommendations: Record<string, string | null> = {}
        let hasFailures = false

        results.forEach((result, index) => {
          const productId = productIds[index]

          if (result.status === 'fulfilled') {
            nextRecommendations[productId] = result.value.batches.find((batch) => batch.isUseFirst)?.batchId ?? null
            return
          }

          hasFailures = true
          nextRecommendations[productId] = null
        })

        setRecommendedBatchIdsByProduct(nextRecommendations)

        if (hasFailures) {
          setLoadError((current) => current || 'Some FIFO recommendations could not be loaded.')
        }
      })

    return () => {
      isCancelled = true
    }
  }, [batches, token])

  function clearEditor() {
    setSelectedBatchId(null)
    setForm({
      ...emptyForm,
      productId: availableProducts[0]?.id ?? '',
    })
    setFieldErrors({})
  }

  const availableProducts = products.filter((product) => product.isActive || product.id === form.productId)
  const recommendedBatchIds = new Set(
    Object.values(recommendedBatchIdsByProduct).filter((value): value is string => Boolean(value)),
  )

  useEffect(() => {
    if (!selectedBatchId && availableProducts.length > 0 && !form.productId) {
      setForm((current) => ({ ...current, productId: availableProducts[0].id }))
    }
  }, [availableProducts, form.productId, selectedBatchId])

  function validateForm() {
    const nextErrors: ValidationErrors = {}
    const quantity = Number(form.quantity)
    const unitCost = Number(form.unitCost)

    if (!form.productId) {
      nextErrors.ProductId = ['Product is required.']
    }

    if (!form.batchNumber.trim()) {
      nextErrors.BatchNumber = ['Batch number is required.']
    }

    if (!form.manufactureDate) {
      nextErrors.ManufactureDate = ['Manufacture date is required.']
    }

    if (!form.expirationDate) {
      nextErrors.ExpirationDate = ['Expiration date is required.']
    }

    if (form.manufactureDate && form.expirationDate && form.expirationDate <= form.manufactureDate) {
      nextErrors.ExpirationDate = ['Expiration date must be later than the manufacture date.']
    }

    if (!Number.isInteger(quantity) || quantity < 0) {
      nextErrors.Quantity = ['Quantity cannot be negative.']
    }

    if (Number.isNaN(unitCost) || unitCost < 0) {
      nextErrors.UnitCost = ['Unit cost cannot be negative.']
    }

    return nextErrors
  }

  function handleEdit(batch: Batch) {
    setSelectedBatchId(batch.id)
    setForm({
      productId: batch.productId,
      batchNumber: batch.batchNumber,
      manufactureDate: batch.manufactureDate,
      expirationDate: batch.expirationDate,
      quantity: String(batch.quantity),
      unitCost: batch.unitCost.toFixed(2),
    })
    setFieldErrors({})
    setNotice('')
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (!token) {
      return
    }

    const nextErrors = validateForm()

    if (Object.keys(nextErrors).length > 0) {
      setFieldErrors(nextErrors)
      return
    }

    setIsSubmitting(true)
    setFieldErrors({})
    setLoadError('')

    try {
      const payload = toPayload(form)

      if (selectedBatchId) {
        await updateBatch(token, selectedBatchId, payload)
        setNotice('Batch updated.')
      } else {
        await createBatch(token, payload)
        setNotice('Batch created.')
      }

      clearEditor()
      setRefreshIndex((current) => current + 1)
    } catch (error) {
      if (error instanceof ApiError) {
        setFieldErrors(error.fieldErrors)
      }

      setLoadError(toMessage(error, 'Unable to save batch.'))
    } finally {
      setIsSubmitting(false)
    }
  }

  async function handleDelete(batch: Batch) {
    if (!token) {
      return
    }

    const confirmed = window.confirm(`Soft delete batch "${batch.batchNumber}"?`)

    if (!confirmed) {
      return
    }

    setDeletingBatchId(batch.id)
    setLoadError('')

    try {
      await deleteBatch(token, batch.id)
      setNotice('Batch deleted.')

      if (selectedBatchId === batch.id) {
        clearEditor()
      }

      setRefreshIndex((current) => current + 1)
    } catch (error) {
      setLoadError(toMessage(error, 'Unable to delete batch.'))
    } finally {
      setDeletingBatchId(null)
    }
  }

  return (
    <>
      <header className="topbar">
        <div>
          <span className="eyebrow">Traceability</span>
          <h2 className="page-title">Batches</h2>
          <p className="page-copy">
            Record manufacture and expiration timelines, available quantity, and unit cost for every batch in stock.
          </p>
        </div>

        <div className="status-chip">
          <span className="status-dot" aria-hidden="true" />
          {canManage ? 'Batch editing enabled' : 'Read-only access'}
        </div>
      </header>

      <section className="inventory-layout">
        <article className="surface inventory-primary">
          <div className="surface-header">
            <div>
              <h3>Batch register</h3>
              <p className="surface-copy">Search by batch number, product, or supplier.</p>
            </div>
            <span className="inline-code">{batches.length} shown</span>
          </div>

          <div className="table-toolbar">
            <label className="search-field" htmlFor="batch-search">
              <span>Search batches</span>
              <input
                id="batch-search"
                type="search"
                placeholder="Batch, product, or supplier"
                value={search}
                onChange={(event) => setSearch(event.target.value)}
              />
            </label>

            {canManage ? (
              <button
                type="button"
                className="button-secondary"
                onClick={() => {
                  clearEditor()
                  setNotice('')
                }}
              >
                New batch
              </button>
            ) : null}
          </div>

          {notice ? <div className="info-banner">{notice}</div> : null}
          {loadError ? <div className="error-banner">{loadError}</div> : null}

          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Batch</th>
                  <th>Product</th>
                  <th>Supplier</th>
                  <th>Manufactured</th>
                  <th>Expires</th>
                  <th>Quantity</th>
                  <th>Unit cost</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {!isLoading && batches.length === 0 ? (
                  <tr>
                    <td colSpan={8}>
                      <div className="empty-state">No batches match the current search.</div>
                    </td>
                  </tr>
                ) : null}

                {batches.map((batch) => (
                  <tr key={batch.id} className={selectedBatchId === batch.id ? 'selected-row' : ''}>
                    <td data-label="Batch">
                      <div className="table-cell-stack">
                        <span>{batch.batchNumber}</span>
                        {recommendedBatchIds.has(batch.id) ? <span className="fifo-badge">Use First</span> : null}
                      </div>
                    </td>
                    <td data-label="Product">{batch.productName}</td>
                    <td data-label="Supplier">{batch.supplierName}</td>
                    <td data-label="Manufactured">{formatDate(batch.manufactureDate)}</td>
                    <td data-label="Expires">{formatDate(batch.expirationDate)}</td>
                    <td data-label="Quantity">
                      <span className="table-pill">{batch.quantity}</span>
                    </td>
                    <td data-label="Unit cost">{currencyFormatter.format(batch.unitCost)}</td>
                    <td data-label="Actions">
                      <div className="row-actions">
                        <button
                          type="button"
                          className="button-secondary button-compact"
                          onClick={() => navigate(`/batches/${batch.id}/history`)}
                        >
                          History
                        </button>
                        {canManage ? (
                          <>
                            <button type="button" className="button-secondary button-compact" onClick={() => handleEdit(batch)}>
                              Edit
                            </button>
                            <button
                              type="button"
                              className="button-ghost button-compact"
                              onClick={() => handleDelete(batch)}
                              disabled={deletingBatchId === batch.id}
                            >
                              {deletingBatchId === batch.id ? 'Deleting...' : 'Delete'}
                            </button>
                          </>
                        ) : null}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </article>

        <aside className="surface inventory-sidebar">
          {canManage ? (
            <>
              <div className="surface-header">
                <div>
                  <h3>{selectedBatchId ? 'Edit batch' : 'New batch'}</h3>
                  <p className="surface-copy">
                    {availableProducts.length > 0
                      ? 'Validate expiry sequencing and capture quantity without losing traceability.'
                      : 'At least one active product is required before new batches can be recorded.'}
                  </p>
                </div>
              </div>

              {availableProducts.length === 0 ? (
                <div className="subtle-banner">
                  Add or reactivate a product before recording new batches.
                </div>
              ) : null}

              <form className="inventory-form" onSubmit={handleSubmit}>
                <div className="field">
                  <label htmlFor="batch-product">Product</label>
                  <select
                    id="batch-product"
                    value={form.productId}
                    onChange={(event) => setForm((current) => ({ ...current, productId: event.target.value }))}
                    aria-invalid={Boolean(getFieldError(fieldErrors, 'ProductId'))}
                    disabled={availableProducts.length === 0}
                  >
                    {availableProducts.map((product) => (
                      <option key={product.id} value={product.id}>
                        {product.name} - {product.supplierName}
                      </option>
                    ))}
                  </select>
                  {getFieldError(fieldErrors, 'ProductId') ? (
                    <span className="field-error">{getFieldError(fieldErrors, 'ProductId')}</span>
                  ) : null}
                </div>

                <div className="field">
                  <label htmlFor="batch-number">Batch number</label>
                  <input
                    id="batch-number"
                    value={form.batchNumber}
                    onChange={(event) => setForm((current) => ({ ...current, batchNumber: event.target.value }))}
                    aria-invalid={Boolean(getFieldError(fieldErrors, 'BatchNumber'))}
                    required
                  />
                  {getFieldError(fieldErrors, 'BatchNumber') ? (
                    <span className="field-error">{getFieldError(fieldErrors, 'BatchNumber')}</span>
                  ) : null}
                </div>

                <div className="form-grid">
                  <div className="field">
                    <label htmlFor="batch-manufacture">Manufacture date</label>
                    <input
                      id="batch-manufacture"
                      type="date"
                      value={form.manufactureDate}
                      onChange={(event) => setForm((current) => ({ ...current, manufactureDate: event.target.value }))}
                      aria-invalid={Boolean(getFieldError(fieldErrors, 'ManufactureDate'))}
                      required
                    />
                    {getFieldError(fieldErrors, 'ManufactureDate') ? (
                      <span className="field-error">{getFieldError(fieldErrors, 'ManufactureDate')}</span>
                    ) : null}
                  </div>

                  <div className="field">
                    <label htmlFor="batch-expiration">Expiration date</label>
                    <input
                      id="batch-expiration"
                      type="date"
                      value={form.expirationDate}
                      onChange={(event) => setForm((current) => ({ ...current, expirationDate: event.target.value }))}
                      aria-invalid={Boolean(getFieldError(fieldErrors, 'ExpirationDate'))}
                      required
                    />
                    {getFieldError(fieldErrors, 'ExpirationDate') ? (
                      <span className="field-error">{getFieldError(fieldErrors, 'ExpirationDate')}</span>
                    ) : null}
                  </div>
                </div>

                <div className="form-grid">
                  <div className="field">
                    <label htmlFor="batch-quantity">Quantity</label>
                    <input
                      id="batch-quantity"
                      type="number"
                      min="0"
                      step="1"
                      value={form.quantity}
                      onChange={(event) => setForm((current) => ({ ...current, quantity: event.target.value }))}
                      aria-invalid={Boolean(getFieldError(fieldErrors, 'Quantity'))}
                      required
                    />
                    {getFieldError(fieldErrors, 'Quantity') ? (
                      <span className="field-error">{getFieldError(fieldErrors, 'Quantity')}</span>
                    ) : null}
                  </div>

                  <div className="field">
                    <label htmlFor="batch-cost">Unit cost</label>
                    <input
                      id="batch-cost"
                      type="number"
                      min="0"
                      step="0.01"
                      value={form.unitCost}
                      onChange={(event) => setForm((current) => ({ ...current, unitCost: event.target.value }))}
                      aria-invalid={Boolean(getFieldError(fieldErrors, 'UnitCost'))}
                      required
                    />
                    {getFieldError(fieldErrors, 'UnitCost') ? (
                      <span className="field-error">{getFieldError(fieldErrors, 'UnitCost')}</span>
                    ) : null}
                  </div>
                </div>

                <div className="button-row">
                  <button type="submit" className="button-primary" disabled={isSubmitting || availableProducts.length === 0}>
                    {isSubmitting ? 'Saving...' : selectedBatchId ? 'Save batch' : 'Create batch'}
                  </button>
                  <button type="button" className="button-ghost" onClick={clearEditor} disabled={isSubmitting}>
                    Clear
                  </button>
                </div>
              </form>
            </>
          ) : (
            <div className="read-only-card">
              <span className="eyebrow">Access</span>
              <h3>Viewer access keeps this register read-only.</h3>
              <p className="muted">
                Admin and InventoryManager users can manage batches, while Viewer accounts can still search and inspect traceability data.
              </p>
            </div>
          )}
        </aside>
      </section>
    </>
  )
}
