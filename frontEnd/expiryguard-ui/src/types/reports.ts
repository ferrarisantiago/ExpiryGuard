export type MonthlyExpirationTrendPoint = {
  monthLabel: string
  batchCount: number
  valueAtRisk: number
}

export type DashboardSummary = {
  batchesExpiringIn30Days: number
  batchesExpiringIn7Days: number
  expiredBatches: number
  totalStockValueAtRisk: number
  totalProducts: number
  totalSuppliers: number
  monthlyExpirationTrend: MonthlyExpirationTrendPoint[]
}

export type ExpiringByCategory = {
  category: string
  productCount: number
  batchCount: number
  valueAtRisk: number
}

export type TopRiskProduct = {
  productId: string
  productName: string
  category: string
  batchCount: number
  quantityAtRisk: number
  valueAtRisk: number
}

export type ReportTimeframe = 'next7' | 'next30' | 'custom'

export type ReportFilters = {
  timeframe: ReportTimeframe
  startDate?: string
  endDate?: string
  category?: string
  supplierId?: string
}

export type ExpiringSoonReportRow = {
  batchId: string
  product: string
  category: string
  supplierId: string
  supplier: string
  batchNumber: string
  expirationDate: string
  daysRemaining: number
  quantity: number
  unitCost: number
  stockValue: number
}

export type ExpiredStockReportRow = {
  batchId: string
  product: string
  category: string
  supplierId: string
  supplier: string
  batchNumber: string
  expirationDate: string
  daysExpired: number
  quantity: number
  unitCost: number
  stockValue: number
}

export type ValueAtRiskReportRow = {
  batchId: string
  product: string
  category: string
  supplierId: string
  supplier: string
  batchNumber: string
  expirationDate: string
  alertType: 'Normal' | 'Warning' | 'Critical' | 'Expired'
  daysRemaining: number
  quantity: number
  unitCost: number
  valueAtRisk: number
}

export type SupplierExposureReportRow = {
  supplierId: string
  supplier: string
  productCount: number
  batchCount: number
  quantityAtRisk: number
  valueAtRisk: number
  earliestExpirationDate: string | null
}
