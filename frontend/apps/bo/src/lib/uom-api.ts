import { apiRequest } from './api-client';
import type {
  UomListResponse,
  UomResponse,
  CreateUomDto,
  UpdateUomDto
} from '@/types/uom';

/**
 * UOM API client for communicating with backend
 */
export const uomApi = {
  /**
   * Get all UOMs
   */
  getAll: async (): Promise<UomListResponse> => {
    return apiRequest<UomListResponse>('/api/uoms');
  },

  /**
   * Get UOM by ID
   */
  getById: async (id: string): Promise<UomResponse> => {
    return apiRequest<UomResponse>(`/api/uoms/${id}`);
  },

  /**
   * Create new UOM
   */
  create: async (data: CreateUomDto): Promise<UomResponse> => {
    return apiRequest<UomResponse>('/api/uoms', {
      method: 'POST',
      body: JSON.stringify(data),
    });
  },

  /**
   * Update UOM
   */
  update: async (id: string, data: UpdateUomDto): Promise<UomResponse> => {
    return apiRequest<UomResponse>(`/api/uoms/${id}`, {
      method: 'PUT',
      body: JSON.stringify(data),
    });
  },

  /**
   * Delete UOM
   */
  delete: async (id: string): Promise<{ success: boolean; message?: string }> => {
    return apiRequest<{ success: boolean; message?: string }>(`/api/uoms/${id}`, {
      method: 'DELETE',
    });
  },
};
