import { apiRequest } from './api-client';
import type {
  ProductListResponse,
  ProductResponse,
  CreateProductDto,
  UpdateProductDto
} from '@/types/product';

/**
 * Product API client for communicating with backend
 */
export const productApi = {
  /**
   * Get all products
   */
  getAll: async (): Promise<ProductListResponse> => {
    return apiRequest<ProductListResponse>('/api/products');
  },

  /**
   * Get product by ID
   */
  getById: async (id: string): Promise<ProductResponse> => {
    return apiRequest<ProductResponse>(`/api/products/${id}`);
  },

  /**
   * Create new product
   */
  create: async (data: CreateProductDto): Promise<ProductResponse> => {
    return apiRequest<ProductResponse>('/api/products', {
      method: 'POST',
      body: JSON.stringify(data),
    });
  },

  /**
   * Update product
   */
  update: async (id: string, data: UpdateProductDto): Promise<ProductResponse> => {
    return apiRequest<ProductResponse>(`/api/products/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    });
  },

  /**
   * Delete product
   */
  delete: async (id: string): Promise<{ success: boolean; message?: string }> => {
    return apiRequest<{ success: boolean; message?: string }>(`/api/products/${id}`, {
      method: 'DELETE',
    });
  },
};
