/**
 * TypeScript types for Product entities
 * Matches backend DTOs
 */

export interface Product {
  id: string;
  code: string;
  name: string;
  description?: string;
  baseUomId: string;
  baseUomCode: string;
  baseUomName: string;
  skuCode?: string;
  barCode?: string;
  createdAt: string;
  updatedAt?: string;
}

export interface ProductListResponse {
  success: boolean;
  products?: Product[];
  totalCount: number;
}

export interface ProductResponse {
  success: boolean;
  product?: Product;
  message?: string;
}

export interface CreateProductDto {
  code: string;
  name: string;
  description?: string;
  baseUomId: string;
  skuCode?: string;
  barCode?: string;
}

export interface UpdateProductDto {
  code: string;
  name: string;
  description?: string;
  baseUomId: string;
  skuCode?: string;
  barCode?: string;
}
