import { useDeferredValue, useEffect, useState } from 'react'
import {
  ApiError,
  createProduct,
  deleteProduct,
  listProducts,
  listSuppliers,
  updateProduct,
} from '../api/inventoryApi'
import { useAuth } from '../auth/AuthContext'
import type { Product, ProductPayload, Supplier, ValidationErrors } from '../types/inventory'

type ProductFormState = {
  name: string
  category: string
  supplierId: string
  unitPrice: string
  shelfLifeDays: string
  isActive: boolean
}

const currencyFormatter = new Intl.NumberFormat('en-US', {
  style: 'currency',
  currency: 'USD',
})

const emptyForm: ProductFormState = {
  name: '',
  category: '',
  supplierId: '',
  unitPrice: '0.00',
  shelfLifeDays: '30',
  isActive: true,
}

function getFieldError(errors: ValidationErrors, key: string) {
  return errors[key]?.[0] ?? ''
}

function toMessage(error: unknown, fallback: string) {
  return error instanceof Error ? error.message : fallback
}

function toPayload(form: ProductFormState): ProductPayload {
  return {
    name: form.name.trim(),
    category: form.category.trim(),
    supplierId: form.supplierId,
    unitPrice: Number(form.unitPrice),
    shelfLifeDays: Number(form.shelfLifeDays),
    isActive: form.isActive,
  }
}

export function ProductsPage() {
  const { token, user } = useAuth()
  const canManage = user?.role === 'Admin' || user?.role === 'InventoryManager'
  const [products, setProducts] = useState<Product[]>([])
  const [suppliers, setSuppliers] = useState<Supplier[]>([])
  const [search, setSearch] = useState('')
  const deferredSearch = useDeferredValue(search)
  const [selectedProductId, setSelectedProductId] = useState<string | null>(null)
  const [form, setForm] = useState<ProductFormState>(emptyForm)
  const [fieldErrors, setFieldErrors] = useState<ValidationErrors>({})
  const [loadError, setLoadError] = useState('')
  const [notice, setNotice] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [refreshIndex, setRefreshIndex] = useState(0)
  const [deletingProductId, setDeletingProductId] = useState<string | null>(null)

  useEffect(() => {
    if (!token) {
      return
    }

    let isCancelled = false

    void listSuppliers(token)
      .then((data) => {
        if (!isCancelled) {
          setSuppliers(data)
        }
      })
      .catch((error) => {
        if (!isCancelled) {
          setLoadError(toMessage(error, 'Unable to load suppliers.'))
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

    let isCancelled = false
    setIsLoading(true)

    void listProducts(token, deferredSearch)
      .then((data) => {
        if (isCancelled) {
          return
        }

        setProducts(data)

        if (selectedProductId && !data.some((item) => item.id === selectedProductId)) {
          clearEditor()
        }
      })
      .catch((error) => {
        if (!isCancelled) {
          setLoadError(toMessage(error, 'Unable to load products.'))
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
  }, [deferredSearch, refreshIndex, selectedProductId, token])

  function clearEditor() {
    setSelectedProductId(null)
    setForm({
      ...emptyForm,
      supplierId: suppliers[0]?.id ?? '',
    })
    setFieldErrors({})
  }

  useEffect(() => {
    if (!selectedProductId && suppliers.length > 0 && !form.supplierId) {
      setForm((current) => ({ ...current, supplierId: suppliers[0].id }))
    }
  }, [form.supplierId, selectedProductId, suppliers])

  function validateForm() {
    const nextErrors: ValidationErrors = {}
    const unitPrice = Number(form.unitPrice)
    const shelfLifeDays = Number(form.shelfLifeDays)

    if (!form.name.trim()) {
      nextErrors.Name = ['Product name is required.']
    }

    if (!form.category.trim()) {
      nextErrors.Category = ['Category is required.']
    }

    if (!form.supplierId) {
      nextErrors.SupplierId = ['Supplier is required.']
    }

    if (Number.isNaN(unitPrice) || unitPrice < 0) {
      nextErrors.UnitPrice = ['Unit price cannot be negative.']
    }

    if (!Number.isInteger(shelfLifeDays) || shelfLifeDays <= 0) {
      nextErrors.ShelfLifeDays = ['Shelf life must be greater than zero.']
    }

    return nextErrors
  }

  function handleEdit(product: Product) {
    setSelectedProductId(product.id)
    setForm({
      name: product.name,
      category: product.category,
      supplierId: product.supplierId,
      unitPrice: product.unitPrice.toFixed(2),
      shelfLifeDays: String(product.shelfLifeDays),
      isActive: product.isActive,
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

      if (selectedProductId) {
        await updateProduct(token, selectedProductId, payload)
        setNotice('Product updated.')
      } else {
        await createProduct(token, payload)
        setNotice('Product created.')
      }

      clearEditor()
      setRefreshIndex((current) => current + 1)
    } catch (error) {
      if (error instanceof ApiError) {
        setFieldErrors(error.fieldErrors)
      }

      setLoadError(toMessage(error, 'Unable to save product.'))
    } finally {
      setIsSubmitting(false)
    }
  }

  async function handleDelete(product: Product) {
    if (!token) {
      return
    }

    const confirmed = window.confirm(`Soft delete product "${product.name}"?`)

    if (!confirmed) {
      return
    }

    setDeletingProductId(product.id)
    setLoadError('')

    try {
      await deleteProduct(token, product.id)
      setNotice('Product deleted.')

      if (selectedProductId === product.id) {
        clearEditor()
      }

      setRefreshIndex((current) => current + 1)
    } catch (error) {
      setLoadError(toMessage(error, 'Unable to delete product.'))
    } finally {
      setDeletingProductId(null)
    }
  }

  const hasSuppliers = suppliers.length > 0

  return (
    <>
      <header className="topbar">
        <div>
          <span className="eyebrow">Inventory foundation</span>
          <h2 className="page-title">Products</h2>
          <p className="page-copy">
            Manage the product catalog, supplier links, pricing, shelf life, and active availability in one place.
          </p>
        </div>

        <div className="status-chip">
          <span className="status-dot" aria-hidden="true" />
          {canManage ? 'Catalog editing enabled' : 'Read-only access'}
        </div>
      </header>

      <section className="inventory-layout">
        <article className="surface inventory-primary">
          <div className="surface-header">
            <div>
              <h3>Product catalog</h3>
              <p className="surface-copy">Search by product, category, or supplier.</p>
            </div>
            <span className="inline-code">{products.length} shown</span>
          </div>

          <div className="table-toolbar">
            <label className="search-field" htmlFor="product-search">
              <span>Search products</span>
              <input
                id="product-search"
                type="search"
                placeholder="Product, category, or supplier"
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
                New product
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
                  <th>Category</th>
                  <th>Supplier</th>
                  <th>Unit price</th>
                  <th>Shelf life</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {!isLoading && products.length === 0 ? (
                  <tr>
                    <td colSpan={7}>
                      <div className="empty-state">No products match the current search.</div>
                    </td>
                  </tr>
                ) : null}

                {products.map((product) => (
                  <tr key={product.id} className={selectedProductId === product.id ? 'selected-row' : ''}>
                    <td data-label="Name">{product.name}</td>
                    <td data-label="Category">{product.category}</td>
                    <td data-label="Supplier">{product.supplierName}</td>
                    <td data-label="Unit price">{currencyFormatter.format(product.unitPrice)}</td>
                    <td data-label="Shelf life">{product.shelfLifeDays} days</td>
                    <td data-label="Status">
                      <span className={`table-pill${product.isActive ? ' success' : ''}`}>
                        {product.isActive ? 'Active' : 'Inactive'}
                      </span>
                    </td>
                    <td data-label="Actions">
                      <div className="row-actions">
                        {canManage ? (
                          <>
                            <button type="button" className="button-secondary button-compact" onClick={() => handleEdit(product)}>
                              Edit
                            </button>
                            <button
                              type="button"
                              className="button-ghost button-compact"
                              onClick={() => handleDelete(product)}
                              disabled={deletingProductId === product.id}
                            >
                              {deletingProductId === product.id ? 'Deleting...' : 'Delete'}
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
                  <h3>{selectedProductId ? 'Edit product' : 'New product'}</h3>
                  <p className="surface-copy">
                    {hasSuppliers
                      ? 'Keep pricing, supplier links, and activation status aligned with operations.'
                      : 'Products need at least one supplier before they can be created.'}
                  </p>
                </div>
              </div>

              {!hasSuppliers ? (
                <div className="subtle-banner">
                  {user?.role === 'Admin'
                    ? 'Create a supplier first, then return here to add products.'
                    : 'An admin needs to create a supplier before products can be added.'}
                </div>
              ) : null}

              <form className="inventory-form" onSubmit={handleSubmit}>
                <div className="field">
                  <label htmlFor="product-name">Name</label>
                  <input
                    id="product-name"
                    value={form.name}
                    onChange={(event) => setForm((current) => ({ ...current, name: event.target.value }))}
                    aria-invalid={Boolean(getFieldError(fieldErrors, 'Name'))}
                    required
                  />
                  {getFieldError(fieldErrors, 'Name') ? <span className="field-error">{getFieldError(fieldErrors, 'Name')}</span> : null}
                </div>

                <div className="field">
                  <label htmlFor="product-category">Category</label>
                  <input
                    id="product-category"
                    value={form.category}
                    onChange={(event) => setForm((current) => ({ ...current, category: event.target.value }))}
                    aria-invalid={Boolean(getFieldError(fieldErrors, 'Category'))}
                    required
                  />
                  {getFieldError(fieldErrors, 'Category') ? (
                    <span className="field-error">{getFieldError(fieldErrors, 'Category')}</span>
                  ) : null}
                </div>

                <div className="field">
                  <label htmlFor="product-supplier">Supplier</label>
                  <select
                    id="product-supplier"
                    value={form.supplierId}
                    onChange={(event) => setForm((current) => ({ ...current, supplierId: event.target.value }))}
                    aria-invalid={Boolean(getFieldError(fieldErrors, 'SupplierId'))}
                    disabled={!hasSuppliers}
                  >
                    {suppliers.map((supplier) => (
                      <option key={supplier.id} value={supplier.id}>
                        {supplier.name}
                      </option>
                    ))}
                  </select>
                  {getFieldError(fieldErrors, 'SupplierId') ? (
                    <span className="field-error">{getFieldError(fieldErrors, 'SupplierId')}</span>
                  ) : null}
                </div>

                <div className="form-grid">
                  <div className="field">
                    <label htmlFor="product-price">Unit price</label>
                    <input
                      id="product-price"
                      type="number"
                      min="0"
                      step="0.01"
                      value={form.unitPrice}
                      onChange={(event) => setForm((current) => ({ ...current, unitPrice: event.target.value }))}
                      aria-invalid={Boolean(getFieldError(fieldErrors, 'UnitPrice'))}
                      required
                    />
                    {getFieldError(fieldErrors, 'UnitPrice') ? (
                      <span className="field-error">{getFieldError(fieldErrors, 'UnitPrice')}</span>
                    ) : null}
                  </div>

                  <div className="field">
                    <label htmlFor="product-shelf-life">Shelf life days</label>
                    <input
                      id="product-shelf-life"
                      type="number"
                      min="1"
                      step="1"
                      value={form.shelfLifeDays}
                      onChange={(event) => setForm((current) => ({ ...current, shelfLifeDays: event.target.value }))}
                      aria-invalid={Boolean(getFieldError(fieldErrors, 'ShelfLifeDays'))}
                      required
                    />
                    {getFieldError(fieldErrors, 'ShelfLifeDays') ? (
                      <span className="field-error">{getFieldError(fieldErrors, 'ShelfLifeDays')}</span>
                    ) : null}
                  </div>
                </div>

                <label className="checkbox-field">
                  <input
                    type="checkbox"
                    checked={form.isActive}
                    onChange={(event) => setForm((current) => ({ ...current, isActive: event.target.checked }))}
                  />
                  <span>Product is active and available for new batches.</span>
                </label>

                <div className="button-row">
                  <button type="submit" className="button-primary" disabled={isSubmitting || !hasSuppliers}>
                    {isSubmitting ? 'Saving...' : selectedProductId ? 'Save product' : 'Create product'}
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
              <h3>Viewer access keeps this page read-only.</h3>
              <p className="muted">
                Product management is available to Admin and InventoryManager users, while Viewer accounts can browse the catalog.
              </p>
            </div>
          )}
        </aside>
      </section>
    </>
  )
}
