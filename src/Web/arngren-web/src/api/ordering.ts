import { request } from './client';
import type { OrderResponse, OrderStatus, PagedResult } from '../types';

export interface PlaceOrderInput {
  shippingAddress: string;
  lines: { productId: string; quantity: number }[];
}

export const orderingApi = {
  place(input: PlaceOrderInput) {
    return request<OrderResponse>('orders', '/api/orders', { method: 'POST', body: input });
  },

  get(id: string, signal?: AbortSignal) {
    return request<OrderResponse>('orders', `/api/orders/${id}`, { signal });
  },

  list(
    params: { status?: OrderStatus; page?: number; pageSize?: number },
    signal?: AbortSignal,
  ) {
    return request<PagedResult<OrderResponse>>('orders', '/api/orders', {
      query: params,
      signal,
    });
  },

  cancel(id: string, reason: string) {
    return request<OrderResponse>('orders', `/api/orders/${id}/cancel`, {
      method: 'POST',
      body: { reason },
    });
  },

  despatch(id: string) {
    return request<OrderResponse>('orders', `/api/orders/${id}/despatch`, { method: 'POST' });
  },
};
