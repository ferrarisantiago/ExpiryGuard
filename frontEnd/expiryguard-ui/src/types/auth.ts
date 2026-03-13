export type UserRole = 'Admin' | 'InventoryManager' | 'Viewer'

export type AuthUser = {
  id: string
  email: string
  displayName: string
  role: UserRole
}

export type AuthSession = {
  accessToken: string
  expiresAtUtc: string
  user: AuthUser
}

export type LoginRequest = {
  email: string
  password: string
}
