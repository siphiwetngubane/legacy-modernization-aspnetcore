/**
 * These interfaces mirror the DTOs returned by the .NET services. Keeping them
 * in one file makes it obvious when a backend contract changes.
 */

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

/* ---------------------------------------------------------------- identity */

export type Role = 'Admin' | 'Staff' | 'Customer';

export interface UserResponse {
  id: string;
  email: string;
  fullName: string;
  role: Role;
  isActive: boolean;
  createdAtUtc: string;
  lastLoginUtc: string | null;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: UserResponse;
}

/* ----------------------------------------------------------------- catalog */

export interface ProductResponse {
  id: string;
  sku: string;
  name: string;
  description: string;
  categoryId: string;
  categoryName: string;
  price: number;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface CategoryResponse {
  id: string;
  name: string;
  slug: string;
  productCount: number;
}

/* --------------------------------------------------------------- inventory */

export interface StockItemResponse {
  id: string;
  productId: string;
  sku: string;
  quantityOnHand: number;
  quantityReserved: number;
  quantityAvailable: number;
  reorderThreshold: number;
  isBelowReorderThreshold: boolean;
  updatedAtUtc: string;
}

export interface StockMovementResponse {
  id: string;
  quantityDelta: number;
  reason: string;
  reference: string | null;
  occurredAtUtc: string;
}

/* ---------------------------------------------------------------- ordering */

/** Mirrors the OrderStatus enum; the API serialises it as a string. */
export type OrderStatus =
  | 'AwaitingStock'
  | 'Confirmed'
  | 'Rejected'
  | 'Cancelled'
  | 'Despatched';

export interface OrderItemResponse {
  productId: string;
  sku: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface OrderResponse {
  id: string;
  customerId: string;
  shippingAddress: string;
  status: OrderStatus;
  statusReason: string | null;
  totalAmount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
  items: OrderItemResponse[];
}
