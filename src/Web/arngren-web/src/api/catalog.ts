import { request } from './client';
import type { CategoryResponse, PagedResult, ProductResponse } from '../types';

export type ProductQuery = {
  search?: string;
  categoryId?: string;
  includeInactive?: boolean;
  page?: number;
  pageSize?: number;
};

export interface CreateProductInput {
  sku: string;
  name: string;
  description: string;
  categoryId: string;
  price: number;
  initialStock: number;
}

export const catalogApi = {
  listProducts(query: ProductQuery, signal?: AbortSignal) {
    return request<PagedResult<ProductResponse>>('catalog', '/api/products', {
      query,
      anonymous: true,
      signal,
    });
  },

  getProduct(id: string, signal?: AbortSignal) {
    return request<ProductResponse>('catalog', `/api/products/${id}`, { anonymous: true, signal });
  },

  listCategories(signal?: AbortSignal) {
    return request<CategoryResponse[]>('catalog', '/api/categories', { anonymous: true, signal });
  },

  createCategory(name: string) {
    return request<CategoryResponse>('catalog', '/api/categories', {
      method: 'POST',
      body: { name },
    });
  },

  createProduct(input: CreateProductInput) {
    return request<ProductResponse>('catalog', '/api/products', { method: 'POST', body: input });
  },

  changePrice(id: string, price: number) {
    return request<ProductResponse>('catalog', `/api/products/${id}/price`, {
      method: 'PATCH',
      body: { price },
    });
  },

  discontinue(id: string) {
    return request<void>('catalog', `/api/products/${id}`, { method: 'DELETE' });
  },
};
