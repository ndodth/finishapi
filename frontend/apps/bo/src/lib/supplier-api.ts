/**
 * API client for Supplier operations
 */

import { apiRequest } from './api-client';
import type {
  Supplier,
  CreateSupplierDto,
  UpdateSupplierDto,
  CreateSupplierProductDto,
  SupplierPagedResponse,
  SupplierResponse,
  SupplierProductsResponse,
} from '@/types/supplier';

export const supplierApi = {
  /**
   * Get supplier by ID
   */
  getById: async (id: string, includeProducts = false): Promise<SupplierResponse> => {
    return apiRequest<SupplierResponse>(
      `/api/suppliers/${id}?includeProducts=${includeProducts}`
    );
  },

  /**
   * Get suppliers with pagination
   */
  getPaged: async (params: {
    pageNumber?: number;
    pageSize?: number;
    searchTerm?: string;
    activeOnly?: boolean;
  }): Promise<SupplierPagedResponse> => {
    const queryParams = new URLSearchParams();
    queryParams.append('pageNumber', String(params.pageNumber || 1));
    queryParams.append('pageSize', String(params.pageSize || 10));
    if (params.searchTerm) queryParams.append('searchTerm', params.searchTerm);
    if (params.activeOnly !== undefined)
      queryParams.append('activeOnly', String(params.activeOnly));

    return apiRequest<SupplierPagedResponse>(
      `/api/suppliers/paged?${queryParams.toString()}`
    );
  },

  /**
   * Create new supplier
   */
  create: async (data: CreateSupplierDto): Promise<SupplierResponse> => {
    return apiRequest<SupplierResponse>('/api/suppliers', {
      method: 'POST',
      body: JSON.stringify({ supplier: data }),
    });
  },

  /**
   * Update existing supplier
   */
  update: async (id: string, data: UpdateSupplierDto): Promise<SupplierResponse> => {
    return apiRequest<SupplierResponse>(`/api/suppliers/${id}`, {
      method: 'PUT',
      body: JSON.stringify({ supplier: data }),
    });
  },

  /**
   * Delete supplier (soft delete)
   */
  delete: async (id: string): Promise<{ success: boolean; message?: string }> => {
    return apiRequest<{ success: boolean; message?: string }>(
      `/api/suppliers/${id}`,
      {
        method: 'DELETE',
      }
    );
  },

  /**
   * Get supplier products
   */
  getProducts: async (
    supplierId: string,
    activeOnly = true
  ): Promise<SupplierProductsResponse> => {
    return apiRequest<SupplierProductsResponse>(
      `/api/suppliers/${supplierId}/products?activeOnly=${activeOnly}`
    );
  },

  /**
   * Create supplier product
   */
  createProduct: async (
    supplierId: string,
    data: CreateSupplierProductDto
  ): Promise<SupplierProductsResponse> => {
    return apiRequest<SupplierProductsResponse>(
      `/api/suppliers/${supplierId}/products`,
      {
        method: 'POST',
        body: JSON.stringify({ supplierProduct: data }),
      }
    );
  },
};
