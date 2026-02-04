/**
 * TypeScript types for Supplier entities
 * Matches backend DTOs
 */

export interface Supplier {
  id: string;
  code: string;
  name: string;
  contactPerson?: string;
  contactPhone?: string;
  contactEmail?: string;
  address?: string;
  taxId?: string;
  paymentTerms?: string;
  currency: string;
  notes?: string;
  rating?: number;
  active: boolean;
  createdAt: string;
  updatedAt?: string;
  createdBy?: string;
  updatedBy?: string;
}

export interface SupplierProduct {
  id: string;
  supplierId: string;
  supplierName: string;
  productId: string;
  productName: string;
  supplierProductCode?: string;
  supplierProductName?: string;
  uomId: string;
  uomName: string;
  unitPrice?: number;
  currency: string;
  minOrderQty?: number;
  leadTimeDays?: number;
  isPreferred: boolean;
  active: boolean;
  effectiveFrom: string;
  effectiveTo?: string;
  notes?: string;
  createdAt: string;
  updatedAt?: string;
}

export interface CreateSupplierDto {
  code: string;
  name: string;
  contactPerson?: string;
  contactPhone?: string;
  contactEmail?: string;
  address?: string;
  taxId?: string;
  paymentTerms?: string;
  currency?: string;
  notes?: string;
  rating?: number;
  active?: boolean;
  products?: CreateSupplierProductDto[];
}

export interface UpdateSupplierDto {
  id: string;
  code: string;
  name: string;
  contactPerson?: string;
  contactPhone?: string;
  contactEmail?: string;
  address?: string;
  taxId?: string;
  paymentTerms?: string;
  currency?: string;
  notes?: string;
  rating?: number;
  active?: boolean;
}

export interface CreateSupplierProductDto {
  supplierId?: string;  // Optional when creating with supplier
  productId: string;
  supplierProductCode?: string;
  supplierProductName?: string;
  uomId: string;
  unitPrice?: number;
  currency?: string;
  minOrderQty?: number;
  leadTimeDays?: number;
  isPreferred?: boolean;
  active?: boolean;
  effectiveFrom?: string;  // Optional, defaults to now if not provided
  effectiveTo?: string;
  notes?: string;
}

export interface SupplierPagedResponse {
  success: boolean;
  message?: string;
  suppliers?: Supplier[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
}

export interface SupplierResponse {
  success: boolean;
  message?: string;
  supplier?: Supplier;
  products?: SupplierProduct[];
}

export interface SupplierProductsResponse {
  success: boolean;
  message?: string;
  supplierProducts?: SupplierProduct[];
}
