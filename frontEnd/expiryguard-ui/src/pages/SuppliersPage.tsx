import { useDeferredValue, useEffect, useState } from 'react'
import { ApiError, createSupplier, deleteSupplier, listSuppliers, updateSupplier } from '../api/inventoryApi'
import { useAuth } from '../auth/AuthContext'
import type { Supplier, SupplierPayload, ValidationErrors } from '../types/inventory'

type SupplierFormState = {
  name: string
  contactName: string
  email: string
  phone: string
}

const emptyForm: SupplierFormState = {
  name: '',
  contactName: '',
  email: '',
  phone: '',
}

function getFieldError(errors: ValidationErrors, key: string) {
  return errors[key]?.[0] ?? ''
}

function toMessage(error: unknown, fallback: string) {
  return error instanceof Error ? error.message : fallback
}

function toPayload(form: SupplierFormState): SupplierPayload {
  return {
    name: form.name.trim(),
    contactName: form.contactName.trim(),
    email: form.email.trim(),
    phone: form.phone.trim(),
  }
}

export function SuppliersPage() {
  const { token, user } = useAuth()
  const canManage = user?.role === 'Admin'
  const [suppliers, setSuppliers] = useState<Supplier[]>([])
  const [search, setSearch] = useState('')
  const deferredSearch = useDeferredValue(search)
  const [selectedSupplierId, setSelectedSupplierId] = useState<string | null>(null)
  const [form, setForm] = useState<SupplierFormState>(emptyForm)
  const [fieldErrors, setFieldErrors] = useState<ValidationErrors>({})
  const [loadError, setLoadError] = useState('')
  const [notice, setNotice] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [refreshIndex, setRefreshIndex] = useState(0)
  const [deletingSupplierId, setDeletingSupplierId] = useState<string | null>(null)

  useEffect(() => {
    if (!token) {
      return
    }

    let isCancelled = false
    setIsLoading(true)

    void listSuppliers(token, deferredSearch)
      .then((data) => {
        if (isCancelled) {
          return
        }

        setSuppliers(data)

        if (selectedSupplierId && !data.some((item) => item.id === selectedSupplierId)) {
          clearEditor()
        }
      })
      .catch((error) => {
        if (!isCancelled) {
          setLoadError(toMessage(error, 'Unable to load suppliers.'))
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
  }, [deferredSearch, refreshIndex, selectedSupplierId, token])

  function clearEditor() {
    setSelectedSupplierId(null)
    setForm(emptyForm)
    setFieldErrors({})
  }

  function validateForm() {
    const nextErrors: ValidationErrors = {}

    if (!form.name.trim()) {
      nextErrors.Name = ['Supplier name is required.']
    }

    if (!form.contactName.trim()) {
      nextErrors.ContactName = ['Contact name is required.']
    }

    return nextErrors
  }

  function handleEdit(supplier: Supplier) {
    setSelectedSupplierId(supplier.id)
    setForm({
      name: supplier.name,
      contactName: supplier.contactName,
      email: supplier.email,
      phone: supplier.phone,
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

      if (selectedSupplierId) {
        await updateSupplier(token, selectedSupplierId, payload)
        setNotice('Supplier updated.')
      } else {
        await createSupplier(token, payload)
        setNotice('Supplier created.')
      }

      clearEditor()
      setRefreshIndex((current) => current + 1)
    } catch (error) {
      if (error instanceof ApiError) {
        setFieldErrors(error.fieldErrors)
      }

      setLoadError(toMessage(error, 'Unable to save supplier.'))
    } finally {
      setIsSubmitting(false)
    }
  }

  async function handleDelete(supplier: Supplier) {
    if (!token) {
      return
    }

    const confirmed = window.confirm(`Soft delete supplier "${supplier.name}"?`)

    if (!confirmed) {
      return
    }

    setDeletingSupplierId(supplier.id)
    setLoadError('')

    try {
      await deleteSupplier(token, supplier.id)
      setNotice('Supplier deleted.')

      if (selectedSupplierId === supplier.id) {
        clearEditor()
      }

      setRefreshIndex((current) => current + 1)
    } catch (error) {
      setLoadError(toMessage(error, 'Unable to delete supplier.'))
    } finally {
      setDeletingSupplierId(null)
    }
  }

  return (
    <>
      <header className="topbar">
        <div>
          <span className="eyebrow">Partner records</span>
          <h2 className="page-title">Suppliers</h2>
          <p className="page-copy">
            Keep supplier contacts current so product ownership stays traceable and purchasing decisions stay fast.
          </p>
        </div>

        <div className="status-chip">
          <span className="status-dot" aria-hidden="true" />
          {canManage ? 'Admin editing enabled' : 'Read-only access'}
        </div>
      </header>

      <section className="inventory-layout">
        <article className="surface inventory-primary">
          <div className="surface-header">
            <div>
              <h3>Supplier directory</h3>
              <p className="surface-copy">Search by supplier, contact, email, or phone.</p>
            </div>
            <span className="inline-code">{suppliers.length} shown</span>
          </div>

          <div className="table-toolbar">
            <label className="search-field" htmlFor="supplier-search">
              <span>Search suppliers</span>
              <input
                id="supplier-search"
                type="search"
                placeholder="Name, contact, or email"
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
                New supplier
              </button>
            ) : null}
          </div>

          {notice ? <div className="info-banner">{notice}</div> : null}
          {loadError ? <div className="error-banner">{loadError}</div> : null}

          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Contact</th>
                  <th>Email</th>
                  <th>Phone</th>
                  <th>Products</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {!isLoading && suppliers.length === 0 ? (
                  <tr>
                    <td colSpan={6}>
                      <div className="empty-state">No suppliers match the current search.</div>
                    </td>
                  </tr>
                ) : null}

                {suppliers.map((supplier) => (
                  <tr key={supplier.id} className={selectedSupplierId === supplier.id ? 'selected-row' : ''}>
                    <td data-label="Name">{supplier.name}</td>
                    <td data-label="Contact">{supplier.contactName}</td>
                    <td data-label="Email">{supplier.email || 'Not set'}</td>
                    <td data-label="Phone">{supplier.phone || 'Not set'}</td>
                    <td data-label="Products">
                      <span className="table-pill">{supplier.productCount}</span>
                    </td>
                    <td data-label="Actions">
                      <div className="row-actions">
                        {canManage ? (
                          <>
                            <button type="button" className="button-secondary button-compact" onClick={() => handleEdit(supplier)}>
                              Edit
                            </button>
                            <button
                              type="button"
                              className="button-ghost button-compact"
                              onClick={() => handleDelete(supplier)}
                              disabled={deletingSupplierId === supplier.id}
                            >
                              {deletingSupplierId === supplier.id ? 'Deleting...' : 'Delete'}
                            </button>
                          </>
                        ) : (
                          <span className="muted">View only</span>
                        )}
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
                  <h3>{selectedSupplierId ? 'Edit supplier' : 'New supplier'}</h3>
                  <p className="surface-copy">
                    {selectedSupplierId
                      ? 'Update contact details and keep downstream product links intact.'
                      : 'Add a supplier before assigning it to products.'}
                  </p>
                </div>
              </div>

              <form className="inventory-form" onSubmit={handleSubmit}>
                <div className="field">
                  <label htmlFor="supplier-name">Name</label>
                  <input
                    id="supplier-name"
                    value={form.name}
                    onChange={(event) => setForm((current) => ({ ...current, name: event.target.value }))}
                    aria-invalid={Boolean(getFieldError(fieldErrors, 'Name'))}
                    required
                  />
                  {getFieldError(fieldErrors, 'Name') ? <span className="field-error">{getFieldError(fieldErrors, 'Name')}</span> : null}
                </div>

                <div className="field">
                  <label htmlFor="supplier-contact">Contact name</label>
                  <input
                    id="supplier-contact"
                    value={form.contactName}
                    onChange={(event) => setForm((current) => ({ ...current, contactName: event.target.value }))}
                    aria-invalid={Boolean(getFieldError(fieldErrors, 'ContactName'))}
                    required
                  />
                  {getFieldError(fieldErrors, 'ContactName') ? (
                    <span className="field-error">{getFieldError(fieldErrors, 'ContactName')}</span>
                  ) : null}
                </div>

                <div className="field">
                  <label htmlFor="supplier-email">Email</label>
                  <input
                    id="supplier-email"
                    type="email"
                    value={form.email}
                    onChange={(event) => setForm((current) => ({ ...current, email: event.target.value }))}
                    aria-invalid={Boolean(getFieldError(fieldErrors, 'Email'))}
                  />
                  {getFieldError(fieldErrors, 'Email') ? <span className="field-error">{getFieldError(fieldErrors, 'Email')}</span> : null}
                </div>

                <div className="field">
                  <label htmlFor="supplier-phone">Phone</label>
                  <input
                    id="supplier-phone"
                    value={form.phone}
                    onChange={(event) => setForm((current) => ({ ...current, phone: event.target.value }))}
                    aria-invalid={Boolean(getFieldError(fieldErrors, 'Phone'))}
                  />
                  {getFieldError(fieldErrors, 'Phone') ? <span className="field-error">{getFieldError(fieldErrors, 'Phone')}</span> : null}
                </div>

                <div className="button-row">
                  <button type="submit" className="button-primary" disabled={isSubmitting}>
                    {isSubmitting ? 'Saving...' : selectedSupplierId ? 'Save supplier' : 'Create supplier'}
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
              <h3>Supplier management is admin-only.</h3>
              <p className="muted">
                You can review supplier details here, but creating, editing, and deleting suppliers requires the Admin role.
              </p>
            </div>
          )}
        </aside>
      </section>
    </>
  )
}
