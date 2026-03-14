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

export type FifoRecommendationBatch = {
  batchId: string
  batchNumber: string
  manufactureDate: string
  expirationDate: string
  quantity: number
  rank: number
  isUseFirst: boolean
}

export type FifoRecommendation = {
  productId: string
  productName: string
  batches: FifoRecommendationBatch[]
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

export type StockMovementType = 'Received' | 'ManualAdjustment' | 'Discarded' | 'Consumed'

export type StockMovement = {
  id: string
  batchId: string
  movementType: StockMovementType
  quantity: number
  createdAt: string
  createdBy: string
  notes: string | null
}

export type BatchPayload = {
  productId: string
  batchNumber: string
  manufactureDate: string
  expirationDate: string
  quantity: number
  unitCost: number
}

export type StockAdjustmentPayload = {
  quantity: number
  notes?: string
}

export type StockDiscardPayload = {
  quantity: number
  notes?: string
}

export type AlertType = 'Normal' | 'Warning' | 'Critical' | 'Expired'

export type InventoryAlert = {
  id: string
  batchId: string
  alertType: AlertType
  createdAt: string
  product: string
  batchNumber: string
  expirationDate: string
  daysRemaining: number
  quantity: number
  valueAtRisk: number
}

export type AlertSummary = {
  totalCount: number
  normalCount: number
  warningCount: number
  criticalCount: number
  expiredCount: number
  totalValueAtRisk: number
  expiringSoonValueAtRisk: number
  expiredValueAtRisk: number
}
