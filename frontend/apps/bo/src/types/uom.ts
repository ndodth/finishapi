/**
 * TypeScript types for UOM entities
 * Matches backend DTOs
 */

export interface Uom {
  id: string;
  code: string;
  name: string;
  createdAt: string;
  updatedAt?: string;
}

export interface UomListResponse {
  success: boolean;
  uoms?: Uom[];
  totalCount: number;
}

export interface UomResponse {
  success: boolean;
  uom?: Uom;
  message?: string;
}

export interface CreateUomDto {
  code: string;
  name: string;
}

export interface UpdateUomDto {
  code: string;
  name: string;
}
