import { request } from './client';
import type { PagedResult, StockItemResponse, StockMovementResponse } from '../types';

export const inventoryApi = {
  listStock(
    params: { sku?: string; onlyBelowThreshold?: boolean; page?: number; pageSize?: number },
    signal?: AbortSignal,
  ) {
    return request<PagedResult<StockItemResponse>>('inventory', '/api/stock', {
      query: params,
      signal,
    });
  },

  /** Anonymous, so the catalogue can show availability without a sign-in. */
  getStock(sku: string, signal?: AbortSignal) {
    return request<StockItemResponse>('inventory', `/api/stock/${encodeURIComponent(sku)}`, {
      anonymous: true,
      signal,
    });
  },

  getMovements(sku: string) {
    return request<StockMovementResponse[]>(
      'inventory',
      `/api/stock/${encodeURIComponent(sku)}/movements`,
    );
  },

  adjust(sku: string, delta: number, reason: string, reference?: string) {
    return request<StockItemResponse>(
      'inventory',
      `/api/stock/${encodeURIComponent(sku)}/adjust`,
      { method: 'POST', body: { delta, reason, reference: reference || null } },
    );
  },

  setThreshold(sku: string, reorderThreshold: number) {
    return request<StockItemResponse>(
      'inventory',
      `/api/stock/${encodeURIComponent(sku)}/threshold`,
      { method: 'PUT', body: { reorderThreshold } },
    );
  },
};
