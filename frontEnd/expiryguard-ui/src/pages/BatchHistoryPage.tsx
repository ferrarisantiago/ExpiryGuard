import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import {
  adjustBatchStock,
  ApiError,
  discardBatchStock,
  getBatch,
  listBatchMovements,
} from '../api/inventoryApi'
import { useAuth } from '../auth/AuthContext'
import type {
  Batch,
  StockAdjustmentPayload,
  StockDiscardPayload,
  StockMovement,
  StockMovementType,
  ValidationErrors,
} from '../types/inventory'

type MovementFormState = {
  quantity: string
  notes: string
}

const emptyAdjustmentForm: MovementFormState = {
  quantity: '',
  notes: '',
}

const emptyDiscardForm: MovementFormState = {
  quantity: '',
  notes: '',
}

const currencyFormatter = new Intl.NumberFormat('en-US', {
  style: 'currency',
  currency: 'USD',
})

const dateFormatter = new Intl.DateTimeFormat(undefined, {
  dateStyle: 'medium',
})

const dateTimeFormatter = new Intl.DateTimeFormat(undefined, {
  dateStyle: 'medium',
  timeStyle: 'short',
})

function toMessage(error: unknown, fallback: string) {
  return error instanceof Error ? error.message : fallback
}

function getFieldError(errors: ValidationErrors, key: string) {
  return errors[key]?.[0] ?? ''
}

function toMovementBadgeClass(value: StockMovementType) {
  return value.replace(/[A-Z]/g, (match, index) => (index === 0 ? match : `-${match}`)).toLowerCase()
}

function formatMovementQuantity(movement: StockMovement) {
  if (movement.movementType === 'Received') {
    return `+${movement.quantity}`
  }

  if (movement.movementType === 'Discarded' || movement.movementType === 'Consumed') {
    return `-${movement.quantity}`
  }

  return movement.quantity > 0 ? `+${movement.quantity}` : String(movement.quantity)
}

function formatDate(value: string) {
  const parsed = new Date(`${value}T00:00:00`)
  return Number.isNaN(parsed.getTime()) ? value : dateFormatter.format(parsed)
}

function formatDateTime(value: string) {
  const parsed = new Date(value)
  return Number.isNaN(parsed.getTime()) ? value : dateTimeFormatter.format(parsed)
}

export function BatchHistoryPage() {
  const navigate = useNavigate()
  const { batchId = '' } = useParams()
  const { token, user } = useAuth()
  const canManage = user?.role === 'Admin' || user?.role === 'InventoryManager'
  const [batch, setBatch] = useState<Batch | null>(null)
  const [movements, setMovements] = useState<StockMovement[]>([])
  const [loadError, setLoadError] = useState('')
  const [notice, setNotice] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [refreshIndex, setRefreshIndex] = useState(0)
  const [adjustmentForm, setAdjustmentForm] = useState<MovementFormState>(emptyAdjustmentForm)
  const [discardForm, setDiscardForm] = useState<MovementFormState>(emptyDiscardForm)
  const [adjustmentErrors, setAdjustmentErrors] = useState<ValidationErrors>({})
  const [discardErrors, setDiscardErrors] = useState<ValidationErrors>({})
  const [isAdjusting, setIsAdjusting] = useState(false)
  const [isDiscarding, setIsDiscarding] = useState(false)

  useEffect(() => {
    if (!token || !batchId) {
      return
    }

    let isCancelled = false
    setIsLoading(true)
    setLoadError('')

    void Promise.all([getBatch(token, batchId), listBatchMovements(token, batchId)])
      .then(([batchData, movementData]) => {
        if (isCancelled) {
          return
        }

        setBatch(batchData)
        setMovements(movementData)
      })
      .catch((error) => {
        if (!isCancelled) {
          setLoadError(toMessage(error, 'Unable to load batch history.'))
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
  }, [batchId, refreshIndex, token])

  function validateAdjustmentForm() {
    const nextErrors: ValidationErrors = {}
    const quantity = Number(adjustmentForm.quantity)

    if (!Number.isInteger(quantity) || quantity === 0) {
      nextErrors.Quantity = ['Adjustment quantity must be a whole number different from zero.']
    }

    return nextErrors
  }

  function validateDiscardForm() {
    const nextErrors: ValidationErrors = {}
    const quantity = Number(discardForm.quantity)

    if (!Number.isInteger(quantity) || quantity <= 0) {
      nextErrors.Quantity = ['Discard quantity must be a positive whole number.']
    }

    if (batch && quantity > batch.quantity) {
      nextErrors.Quantity = ['Discard quantity cannot exceed the current stock.']
    }

    return nextErrors
  }

  async function handleAdjustStock(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (!token || !batchId) {
      return
    }

    const nextErrors = validateAdjustmentForm()

    if (Object.keys(nextErrors).length > 0) {
      setAdjustmentErrors(nextErrors)
      return
    }

    setIsAdjusting(true)
    setAdjustmentErrors({})
    setLoadError('')

    try {
      const payload: StockAdjustmentPayload = {
        quantity: Number(adjustmentForm.quantity),
        notes: adjustmentForm.notes.trim() || undefined,
      }

      await adjustBatchStock(token, batchId, payload)
      setAdjustmentForm(emptyAdjustmentForm)
      setNotice('Stock adjusted and movement recorded.')
      setRefreshIndex((current) => current + 1)
    } catch (error) {
      if (error instanceof ApiError) {
        setAdjustmentErrors(error.fieldErrors)
      }

      setLoadError(toMessage(error, 'Unable to adjust stock.'))
    } finally {
      setIsAdjusting(false)
    }
  }

  async function handleDiscard(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (!token || !batchId) {
      return
    }

    const nextErrors = validateDiscardForm()

    if (Object.keys(nextErrors).length > 0) {
      setDiscardErrors(nextErrors)
      return
    }

    setIsDiscarding(true)
    setDiscardErrors({})
    setLoadError('')

    try {
      const payload: StockDiscardPayload = {
        quantity: Number(discardForm.quantity),
        notes: discardForm.notes.trim() || undefined,
      }

      await discardBatchStock(token, batchId, payload)
      setDiscardForm(emptyDiscardForm)
      setNotice('Stock discarded and movement recorded.')
      setRefreshIndex((current) => current + 1)
    } catch (error) {
      if (error instanceof ApiError) {
        setDiscardErrors(error.fieldErrors)
      }

      setLoadError(toMessage(error, 'Unable to discard stock.'))
    } finally {
      setIsDiscarding(false)
    }
  }

  const stockValue = batch ? batch.quantity * batch.unitCost : 0

  return (
    <>
      <header className="topbar">
        <div>
          <span className="eyebrow">Traceability</span>
          <h2 className="page-title">Batch History</h2>
          <p className="page-copy">
            Review every received, adjusted, discarded, or consumed stock movement for this batch.
          </p>
        </div>

        <div className="button-row">
          <button type="button" className="button-secondary" onClick={() => navigate('/batches')}>
            Back to batches
          </button>
          <div className="status-chip">
            <span className="status-dot" aria-hidden="true" />
            {canManage ? 'Stock actions enabled' : 'Read-only access'}
          </div>
        </div>
      </header>

      {notice ? <div className="info-banner">{notice}</div> : null}
      {loadError ? <div className="error-banner">{loadError}</div> : null}

      <section className="history-summary-grid">
        <article className="stat-card">
          <div className="stat-label">Batch</div>
          <div className="stat-value history-stat-value">{batch?.batchNumber ?? (isLoading ? '...' : '-')}</div>
          <div className="stat-caption">{batch ? `${batch.productName} · ${batch.supplierName}` : 'Loading traceability context.'}</div>
        </article>

        <article className="stat-card">
          <div className="stat-label">Current stock</div>
          <div className="stat-value">{batch?.quantity ?? 0}</div>
          <div className="stat-caption">Units currently available in this batch.</div>
        </article>

        <article className="stat-card">
          <div className="stat-label">Value on hand</div>
          <div className="stat-value history-stat-value">{currencyFormatter.format(stockValue)}</div>
          <div className="stat-caption">Based on the current quantity and unit cost.</div>
        </article>

        <article className="stat-card">
          <div className="stat-label">Expires</div>
          <div className="stat-value history-stat-value">{batch ? formatDate(batch.expirationDate) : '-'}</div>
          <div className="stat-caption">{movements.length} recorded movement{movements.length === 1 ? '' : 's'}.</div>
        </article>
      </section>

      <section className="inventory-layout">
        <article className="surface inventory-primary">
          <div className="surface-header">
            <div>
              <h3>Movement timeline</h3>
              <p className="surface-copy">Newest events appear first so recent stock changes are easy to audit.</p>
            </div>
            <span className="inline-code">{movements.length} events</span>
          </div>

          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Type</th>
                  <th>Quantity</th>
                  <th>Created</th>
                  <th>Created by</th>
                  <th>Notes</th>
                </tr>
              </thead>
              <tbody>
                {!isLoading && movements.length === 0 ? (
                  <tr>
                    <td colSpan={5}>
                      <div className="empty-state">No stock movements have been recorded for this batch yet.</div>
                    </td>
                  </tr>
                ) : null}

                {movements.map((movement) => (
                  <tr key={movement.id}>
                    <td data-label="Type">
                      <span className={`movement-badge ${toMovementBadgeClass(movement.movementType)}`}>
                        {movement.movementType}
                      </span>
                    </td>
                    <td
                      data-label="Quantity"
                      className={`movement-value ${
                        formatMovementQuantity(movement).startsWith('-') ? 'negative' : 'positive'
                      }`}
                    >
                      {formatMovementQuantity(movement)}
                    </td>
                    <td data-label="Created">{formatDateTime(movement.createdAt)}</td>
                    <td data-label="Created by">{movement.createdBy}</td>
                    <td data-label="Notes">{movement.notes ?? <span className="muted">No notes</span>}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </article>

        <aside className="inventory-sidebar history-sidebar-stack">
          <article className="surface">
            <div className="surface-header">
              <div>
                <h3>Batch details</h3>
                <p className="surface-copy">Quick context for the movement trail currently in view.</p>
              </div>
            </div>

            <div className="read-only-card">
              <div>
                <strong>Product</strong>
                <p className="muted">{batch?.productName ?? 'Loading...'}</p>
              </div>
              <div>
                <strong>Supplier</strong>
                <p className="muted">{batch?.supplierName ?? 'Loading...'}</p>
              </div>
              <div>
                <strong>Manufactured</strong>
                <p className="muted">{batch ? formatDate(batch.manufactureDate) : 'Loading...'}</p>
              </div>
              <div>
                <strong>Unit cost</strong>
                <p className="muted">{batch ? currencyFormatter.format(batch.unitCost) : 'Loading...'}</p>
              </div>
            </div>
          </article>

          {canManage ? (
            <>
              <article className="surface">
                <div className="surface-header">
                  <div>
                    <h3>Adjust stock</h3>
                    <p className="surface-copy">Use positive values to add stock and negative values to reduce it.</p>
                  </div>
                </div>

                <form className="inventory-form" onSubmit={handleAdjustStock}>
                  <div className="field">
                    <label htmlFor="adjust-quantity">Quantity delta</label>
                    <input
                      id="adjust-quantity"
                      type="number"
                      step="1"
                      value={adjustmentForm.quantity}
                      onChange={(event) => setAdjustmentForm((current) => ({ ...current, quantity: event.target.value }))}
                      aria-invalid={Boolean(getFieldError(adjustmentErrors, 'Quantity'))}
                      required
                    />
                    {getFieldError(adjustmentErrors, 'Quantity') ? (
                      <span className="field-error">{getFieldError(adjustmentErrors, 'Quantity')}</span>
                    ) : null}
                  </div>

                  <div className="field">
                    <label htmlFor="adjust-notes">Notes</label>
                    <textarea
                      id="adjust-notes"
                      rows={4}
                      value={adjustmentForm.notes}
                      onChange={(event) => setAdjustmentForm((current) => ({ ...current, notes: event.target.value }))}
                    />
                  </div>

                  <div className="button-row">
                    <button type="submit" className="button-primary" disabled={isAdjusting}>
                      {isAdjusting ? 'Saving...' : 'Record adjustment'}
                    </button>
                  </div>
                </form>
              </article>

              <article className="surface">
                <div className="surface-header">
                  <div>
                    <h3>Discard stock</h3>
                    <p className="surface-copy">Record damaged or unusable units removed from the batch.</p>
                  </div>
                </div>

                <form className="inventory-form" onSubmit={handleDiscard}>
                  <div className="field">
                    <label htmlFor="discard-quantity">Discard quantity</label>
                    <input
                      id="discard-quantity"
                      type="number"
                      min="1"
                      step="1"
                      value={discardForm.quantity}
                      onChange={(event) => setDiscardForm((current) => ({ ...current, quantity: event.target.value }))}
                      aria-invalid={Boolean(getFieldError(discardErrors, 'Quantity'))}
                      required
                    />
                    {getFieldError(discardErrors, 'Quantity') ? (
                      <span className="field-error">{getFieldError(discardErrors, 'Quantity')}</span>
                    ) : null}
                  </div>

                  <div className="field">
                    <label htmlFor="discard-notes">Notes</label>
                    <textarea
                      id="discard-notes"
                      rows={4}
                      value={discardForm.notes}
                      onChange={(event) => setDiscardForm((current) => ({ ...current, notes: event.target.value }))}
                    />
                  </div>

                  <div className="button-row">
                    <button type="submit" className="button-primary" disabled={isDiscarding}>
                      {isDiscarding ? 'Saving...' : 'Record discard'}
                    </button>
                  </div>
                </form>
              </article>
            </>
          ) : (
            <article className="surface">
              <div className="read-only-card">
                <span className="eyebrow">Access</span>
                <h3>Viewer access keeps stock actions disabled.</h3>
                <p className="muted">
                  You can inspect the full audit trail here, but only Admin and InventoryManager users can post adjustments or discards.
                </p>
              </div>
            </article>
          )}
        </aside>
      </section>
    </>
  )
}
