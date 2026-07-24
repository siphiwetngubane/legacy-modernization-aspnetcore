import { request } from './client';
import type { AuthResponse, PagedResult, Role, UserResponse } from '../types';

export const identityApi = {
  login(email: string, password: string) {
    return request<AuthResponse>('identity', '/api/auth/login', {
      method: 'POST',
      body: { email, password },
      anonymous: true,
    });
  },

  register(email: string, fullName: string, password: string) {
    return request<AuthResponse>('identity', '/api/auth/register', {
      method: 'POST',
      body: { email, fullName, password },
      anonymous: true,
    });
  },

  me() {
    return request<UserResponse>('identity', '/api/auth/me');
  },

  listUsers(params: { search?: string; page?: number; pageSize?: number }) {
    return request<PagedResult<UserResponse>>('identity', '/api/users', { query: params });
  },

  changeRole(id: string, role: Role) {
    return request<UserResponse>('identity', `/api/users/${id}/role`, {
      method: 'PUT',
      body: { role },
    });
  },

  deactivate(id: string) {
    return request<void>('identity', `/api/users/${id}`, { method: 'DELETE' });
  },
};
