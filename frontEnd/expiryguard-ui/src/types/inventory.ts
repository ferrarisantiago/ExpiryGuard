export type ValidationErrors = Record<string, string[]>

export type Supplier = {
  id: string
  name: string
  contactName: string
  email: string
  phone: string
  productCount: number
}

export type SupplierPayload = {
  name: string
  contactName: string
  email: string
  phone: string
}

export type Product = {
  id: string
  name: string
  category: string
  supplierId: string
  supplierName: string
  unitPrice: number
  shelfLifeDays: number
  isActive: boolean
}

export type ProductPayload = {
  name: string
  category: string
  supplierId: string
  unitPrice: number
  shelfLifeDays: number
  isActive: boolean
}

export type Batch = {
  id: string
  productId: string
  productName: string
  supplierName: string
  batchNumber: string
  manufactureDate: string
  expirationDate: string
  quantity: number
  unitCost: number
}

export type BatchPayload = {
  productId: string
  batchNumber: string
  manufactureDate: string
  expirationDate: string
  quantity: number
  unitCost: number
}
