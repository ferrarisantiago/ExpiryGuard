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
