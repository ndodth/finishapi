# Supplier Management Design

This document outlines the design for Supplier Management features in ProcureFresh, including database schema, API endpoints, and implementation plan.

## Table of Contents
- [Overview](#overview)
- [Database Design](#database-design)
- [Manager Role Permissions](#manager-role-permissions)
- [API Design](#api-design)
- [Implementation Plan](#implementation-plan)
- [Testing Strategy](#testing-strategy)

## Overview

### Business Requirements
1. **Supplier Management**: Manager role can manage supplier information
2. **Product-Supplier Mapping**: Track which products can be ordered from which suppliers
3. **Supplier Pricing**: Each supplier can have different prices for the same product
4. **Lead Time Management**: Track delivery lead time per supplier per product
5. **Preferred Suppliers**: Mark preferred suppliers for each product
6. **Supplier Status**: Track active/inactive suppliers

### User Roles
- **Manager**: Can view, create, update, and manage suppliers and product-supplier mappings
- **Purchaser**: Can view suppliers and create purchase orders
- **Admin/SuperAdmin**: Full access to all supplier management features

---

## Database Design

### 1. Enhanced Supplier Table

The existing `supplier` table will be enhanced with additional fields:

```sql
-- Enhanced supplier table
ALTER TABLE supplier
ADD COLUMN contact_person VARCHAR(256),
ADD COLUMN contact_phone VARCHAR(64),
ADD COLUMN contact_email VARCHAR(256),
ADD COLUMN address TEXT,
ADD COLUMN tax_id VARCHAR(64),
ADD COLUMN payment_terms VARCHAR(64), -- e.g., 'NET30', 'COD', 'NET15'
ADD COLUMN currency VARCHAR(8) DEFAULT 'THB',
ADD COLUMN notes TEXT,
ADD COLUMN rating DECIMAL(3,2), -- 0.00 to 5.00
ADD COLUMN created_by VARCHAR(64),
ADD COLUMN updated_by VARCHAR(64),
ADD CONSTRAINT supplier_created_by_fk FOREIGN KEY (created_by) REFERENCES users(id),
ADD CONSTRAINT supplier_updated_by_fk FOREIGN KEY (updated_by) REFERENCES users(id);

-- Add indexes for better performance
CREATE INDEX idx_supplier_contact_email ON supplier(contact_email);
CREATE INDEX idx_supplier_active ON supplier(active);
CREATE INDEX idx_supplier_rating ON supplier(rating);
```

**Enhanced Supplier Fields:**
| Field | Type | Description |
|-------|------|-------------|
| id | varchar(64) | Primary key (existing) |
| code | varchar(64) | Supplier code (existing) |
| name | varchar(256) | Supplier name (existing) |
| contact_person | varchar(256) | Contact person name |
| contact_phone | varchar(64) | Contact phone number |
| contact_email | varchar(256) | Contact email |
| address | text | Supplier address |
| tax_id | varchar(64) | Tax identification number |
| payment_terms | varchar(64) | Payment terms (NET30, COD, etc.) |
| currency | varchar(8) | Default currency (THB) |
| notes | text | Additional notes |
| rating | decimal(3,2) | Supplier rating (0.00-5.00) |
| active | boolean | Active status (existing) |
| created_by | varchar(64) | User who created the record |
| updated_by | varchar(64) | User who last updated |
| created_at | timestamptz | Creation timestamp (existing) |
| updated_at | timestamptz | Last update timestamp (existing) |

### 2. New Table: supplier_products

This table maps products to suppliers with additional metadata:

```sql
-- New table: supplier_products
CREATE TABLE supplier_products (
    id VARCHAR(64) NOT NULL,
    supplier_id VARCHAR(64) NOT NULL,
    product_id VARCHAR(64) NOT NULL,
    supplier_product_code VARCHAR(64), -- Supplier's code for this product
    supplier_product_name VARCHAR(256), -- Supplier's name for this product
    uom_id VARCHAR(64) NOT NULL, -- Unit of measure
    unit_price NUMERIC(18,4), -- Price per unit
    currency VARCHAR(8) DEFAULT 'THB',
    min_order_qty NUMERIC(18,3), -- Minimum order quantity
    lead_time_days INTEGER, -- Lead time in days
    is_preferred BOOLEAN DEFAULT false, -- Preferred supplier for this product
    active BOOLEAN DEFAULT true,
    effective_from TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    effective_to TIMESTAMPTZ,
    notes TEXT,
    created_by VARCHAR(64),
    updated_by VARCHAR(64),
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT supplier_products_pk PRIMARY KEY (id),
    CONSTRAINT supplier_products_supplier_fk FOREIGN KEY (supplier_id)
        REFERENCES supplier(id) ON DELETE CASCADE,
    CONSTRAINT supplier_products_product_fk FOREIGN KEY (product_id)
        REFERENCES product(id) ON DELETE CASCADE,
    CONSTRAINT supplier_products_uom_fk FOREIGN KEY (uom_id)
        REFERENCES uom(id),
    CONSTRAINT supplier_products_created_by_fk FOREIGN KEY (created_by)
        REFERENCES users(id),
    CONSTRAINT supplier_products_updated_by_fk FOREIGN KEY (updated_by)
        REFERENCES users(id),

    -- Ensure unique supplier-product-uom-date combination
    CONSTRAINT supplier_products_unique UNIQUE (supplier_id, product_id, uom_id, effective_from)
);

-- Indexes for better performance
CREATE INDEX idx_supplier_products_supplier ON supplier_products(supplier_id);
CREATE INDEX idx_supplier_products_product ON supplier_products(product_id);
CREATE INDEX idx_supplier_products_preferred ON supplier_products(is_preferred, active);
CREATE INDEX idx_supplier_products_active ON supplier_products(active);
CREATE INDEX idx_supplier_products_effective ON supplier_products(effective_from, effective_to);
```

**supplier_products Fields:**
| Field | Type | Description |
|-------|------|-------------|
| id | varchar(64) | Primary key |
| supplier_id | varchar(64) | Foreign key to supplier |
| product_id | varchar(64) | Foreign key to product |
| supplier_product_code | varchar(64) | Supplier's code for product |
| supplier_product_name | varchar(256) | Supplier's name for product |
| uom_id | varchar(64) | Unit of measure |
| unit_price | numeric(18,4) | Price per unit |
| currency | varchar(8) | Currency (default THB) |
| min_order_qty | numeric(18,3) | Minimum order quantity |
| lead_time_days | integer | Lead time in days |
| is_preferred | boolean | Preferred supplier flag |
| active | boolean | Active status |
| effective_from | timestamptz | Start date |
| effective_to | timestamptz | End date (null = no end) |
| notes | text | Additional notes |
| created_by | varchar(64) | Created by user |
| updated_by | varchar(64) | Updated by user |
| created_at | timestamptz | Creation timestamp |
| updated_at | timestamptz | Update timestamp |

### 3. Key Generation Configuration

Add key generation for supplier_products:

```sql
-- Key configuration for supplier_products
INSERT INTO key_config (
    key_table,
    key_format,
    key_prefix,
    key_separator,
    running_length,
    reset_period
) VALUES (
    'supplier_products',
    '{PREFIX}-{RUNNO}',
    'SP',
    '-',
    6,
    'none'
);
-- Result: SP-000001, SP-000002, etc.
```

### 4. Database Triggers

Create triggers for auto-generating IDs and updating timestamps:

```sql
-- Trigger for supplier_products ID generation
CREATE OR REPLACE FUNCTION trg_generate_supplier_products_id()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.id IS NULL OR NEW.id = '' THEN
        NEW.id := generate_key('supplier_products');
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trigger_generate_supplier_products_id
    BEFORE INSERT ON supplier_products
    FOR EACH ROW
    EXECUTE FUNCTION trg_generate_supplier_products_id();

-- Trigger for updating updated_at
CREATE OR REPLACE FUNCTION trg_update_supplier_products_timestamp()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at := CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trigger_update_supplier_products_timestamp
    BEFORE UPDATE ON supplier_products
    FOR EACH ROW
    EXECUTE FUNCTION trg_update_supplier_products_timestamp();

-- Trigger for updating supplier updated_at
CREATE OR REPLACE FUNCTION trg_update_supplier_timestamp()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at := CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trigger_update_supplier_timestamp
    BEFORE UPDATE ON supplier
    FOR EACH ROW
    EXECUTE FUNCTION trg_update_supplier_timestamp();
```

### 5. Database Views

Create useful views for common queries:

```sql
-- View: Active supplier products with details
CREATE OR REPLACE VIEW v_active_supplier_products AS
SELECT
    sp.id,
    sp.supplier_id,
    s.code AS supplier_code,
    s.name AS supplier_name,
    sp.product_id,
    p.code AS product_code,
    p.name AS product_name,
    sp.supplier_product_code,
    sp.supplier_product_name,
    sp.uom_id,
    u.code AS uom_code,
    u.name AS uom_name,
    sp.unit_price,
    sp.currency,
    sp.min_order_qty,
    sp.lead_time_days,
    sp.is_preferred,
    sp.effective_from,
    sp.effective_to
FROM supplier_products sp
INNER JOIN supplier s ON sp.supplier_id = s.id
INNER JOIN product p ON sp.product_id = p.id
INNER JOIN uom u ON sp.uom_id = u.id
WHERE sp.active = true
  AND s.active = true
  AND p.active = true
  AND sp.effective_from <= CURRENT_TIMESTAMP
  AND (sp.effective_to IS NULL OR sp.effective_to > CURRENT_TIMESTAMP);

-- View: Preferred suppliers per product
CREATE OR REPLACE VIEW v_preferred_suppliers AS
SELECT
    p.id AS product_id,
    p.code AS product_code,
    p.name AS product_name,
    s.id AS supplier_id,
    s.code AS supplier_code,
    s.name AS supplier_name,
    sp.unit_price,
    sp.currency,
    sp.lead_time_days,
    sp.min_order_qty
FROM supplier_products sp
INNER JOIN supplier s ON sp.supplier_id = s.id
INNER JOIN product p ON sp.product_id = p.id
WHERE sp.active = true
  AND sp.is_preferred = true
  AND s.active = true
  AND p.active = true
  AND sp.effective_from <= CURRENT_TIMESTAMP
  AND (sp.effective_to IS NULL OR sp.effective_to > CURRENT_TIMESTAMP);
```

---

## Manager Role Permissions

### Permission Definitions

Create specific permissions for supplier management:

```sql
-- Supplier permissions
INSERT INTO permissions (resource, action, description) VALUES
('suppliers', 'create', 'Create new suppliers'),
('suppliers', 'read', 'View supplier information'),
('suppliers', 'update', 'Update supplier information'),
('suppliers', 'delete', 'Delete suppliers'),
('suppliers', 'manage', 'Full supplier management access'),

-- Supplier products permissions
('supplier_products', 'create', 'Add products to suppliers'),
('supplier_products', 'read', 'View supplier-product mappings'),
('supplier_products', 'update', 'Update supplier-product mappings'),
('supplier_products', 'delete', 'Remove products from suppliers'),
('supplier_products', 'manage', 'Full supplier-product management');
```

### Role-Permission Mapping

Assign permissions to Manager role:

```sql
-- Get Manager role ID
DO $$
DECLARE
    v_manager_role_id VARCHAR(64);
    v_permission_id VARCHAR(64);
BEGIN
    -- Get Manager role ID
    SELECT id INTO v_manager_role_id FROM roles WHERE name = 'Manager';

    -- Assign supplier permissions
    FOR v_permission_id IN
        SELECT id FROM permissions
        WHERE resource IN ('suppliers', 'supplier_products')
    LOOP
        INSERT INTO role_permissions (role_id, permission_id)
        VALUES (v_manager_role_id, v_permission_id)
        ON CONFLICT DO NOTHING;
    END LOOP;
END $$;
```

### Permission Matrix

| Role | Suppliers | Supplier Products | Notes |
|------|-----------|-------------------|-------|
| **SuperAdmin** | Full (CRUD) | Full (CRUD) | Complete access |
| **Admin** | Full (CRUD) | Full (CRUD) | Complete access |
| **Manager** | Full (CRUD) | Full (CRUD) | Primary supplier management role |
| **Purchaser** | Read | Read | Can view for PO creation |
| **User** | Read (limited) | Read (limited) | Basic viewing only |

---

## API Design

### API Endpoints Structure

Following Clean Architecture and CQRS pattern:

```
/api/suppliers                  # Supplier management
/api/supplier-products          # Supplier-product mapping
```

### 1. Supplier Endpoints

#### GET /api/suppliers
Get list of suppliers with filtering and pagination

**Query Parameters:**
- `page` (int, default: 1) - Page number
- `pageSize` (int, default: 20) - Items per page
- `search` (string) - Search by name, code, or contact
- `active` (boolean) - Filter by active status
- `rating` (decimal) - Filter by minimum rating
- `sortBy` (string) - Sort field (name, code, rating, created_at)
- `sortOrder` (string) - asc or desc

**Response:**
```json
{
  "data": [
    {
      "id": "SUP-000001",
      "code": "SUP001",
      "name": "ABC Supplies Co., Ltd.",
      "contactPerson": "John Doe",
      "contactPhone": "02-123-4567",
      "contactEmail": "john@abc.com",
      "address": "123 Main St, Bangkok",
      "taxId": "0123456789012",
      "paymentTerms": "NET30",
      "currency": "THB",
      "rating": 4.5,
      "active": true,
      "createdAt": "2025-10-20T10:00:00Z",
      "updatedAt": "2025-10-20T10:00:00Z"
    }
  ],
  "pagination": {
    "page": 1,
    "pageSize": 20,
    "totalItems": 50,
    "totalPages": 3
  }
}
```

**CQRS Implementation:**
- **Query**: `GetSuppliersQuery`
- **Handler**: `GetSuppliersQueryHandler`

---

#### GET /api/suppliers/{id}
Get supplier by ID

**Response:**
```json
{
  "id": "SUP-000001",
  "code": "SUP001",
  "name": "ABC Supplies Co., Ltd.",
  "contactPerson": "John Doe",
  "contactPhone": "02-123-4567",
  "contactEmail": "john@abc.com",
  "address": "123 Main St, Bangkok",
  "taxId": "0123456789012",
  "paymentTerms": "NET30",
  "currency": "THB",
  "notes": "Preferred supplier for vegetables",
  "rating": 4.5,
  "active": true,
  "createdBy": "USR-2025100001",
  "updatedBy": "USR-2025100001",
  "createdAt": "2025-10-20T10:00:00Z",
  "updatedAt": "2025-10-20T10:00:00Z"
}
```

**CQRS Implementation:**
- **Query**: `GetSupplierByIdQuery`
- **Handler**: `GetSupplierByIdQueryHandler`

---

#### POST /api/suppliers
Create new supplier

**Request:**
```json
{
  "code": "SUP001",
  "name": "ABC Supplies Co., Ltd.",
  "contactPerson": "John Doe",
  "contactPhone": "02-123-4567",
  "contactEmail": "john@abc.com",
  "address": "123 Main St, Bangkok",
  "taxId": "0123456789012",
  "paymentTerms": "NET30",
  "currency": "THB",
  "notes": "Preferred supplier for vegetables",
  "rating": 4.5,
  "active": true
}
```

**Response:**
```json
{
  "id": "SUP-000001",
  "code": "SUP001",
  "name": "ABC Supplies Co., Ltd.",
  "message": "Supplier created successfully"
}
```

**CQRS Implementation:**
- **Command**: `CreateSupplierCommand`
- **Handler**: `CreateSupplierCommandHandler`

**Permissions Required:** `suppliers:create`

---

#### PUT /api/suppliers/{id}
Update supplier

**Request:**
```json
{
  "name": "ABC Supplies Co., Ltd. (Updated)",
  "contactPerson": "Jane Smith",
  "contactPhone": "02-987-6543",
  "contactEmail": "jane@abc.com",
  "rating": 4.8
}
```

**Response:**
```json
{
  "id": "SUP-000001",
  "message": "Supplier updated successfully"
}
```

**CQRS Implementation:**
- **Command**: `UpdateSupplierCommand`
- **Handler**: `UpdateSupplierCommandHandler`

**Permissions Required:** `suppliers:update`

---

#### DELETE /api/suppliers/{id}
Delete supplier (soft delete - set active = false)

**Response:**
```json
{
  "id": "SUP-000001",
  "message": "Supplier deleted successfully"
}
```

**CQRS Implementation:**
- **Command**: `DeleteSupplierCommand`
- **Handler**: `DeleteSupplierCommandHandler`

**Permissions Required:** `suppliers:delete`

---

### 2. Supplier Products Endpoints

#### GET /api/supplier-products
Get supplier-product mappings with filtering

**Query Parameters:**
- `supplierId` (string) - Filter by supplier ID
- `productId` (string) - Filter by product ID
- `isPreferred` (boolean) - Filter by preferred status
- `isActive` (boolean) - Filter by active status
- `page` (int) - Page number
- `pageSize` (int) - Items per page

**Response:**
```json
{
  "data": [
    {
      "id": "SP-000001",
      "supplierId": "SUP-000001",
      "supplierName": "ABC Supplies Co., Ltd.",
      "productId": "PRD-0001",
      "productCode": "VEG001",
      "productName": "Cabbage",
      "supplierProductCode": "ABC-VEG-001",
      "supplierProductName": "Fresh Cabbage",
      "uomId": "UOM-001",
      "uomName": "kg",
      "unitPrice": 25.50,
      "currency": "THB",
      "minOrderQty": 10.0,
      "leadTimeDays": 2,
      "isPreferred": true,
      "isActive": true,
      "effectiveFrom": "2025-10-20T00:00:00Z",
      "effectiveTo": null
    }
  ],
  "pagination": {
    "page": 1,
    "pageSize": 20,
    "totalItems": 100,
    "totalPages": 5
  }
}
```

**CQRS Implementation:**
- **Query**: `GetSupplierProductsQuery`
- **Handler**: `GetSupplierProductsQueryHandler`

---

#### GET /api/supplier-products/{id}
Get supplier-product mapping by ID

**Response:**
```json
{
  "id": "SP-000001",
  "supplierId": "SUP-000001",
  "productId": "PRD-0001",
  "supplierProductCode": "ABC-VEG-001",
  "supplierProductName": "Fresh Cabbage",
  "uomId": "UOM-001",
  "unitPrice": 25.50,
  "currency": "THB",
  "minOrderQty": 10.0,
  "leadTimeDays": 2,
  "isPreferred": true,
  "isActive": true,
  "effectiveFrom": "2025-10-20T00:00:00Z",
  "effectiveTo": null,
  "notes": "Best quality cabbage supplier",
  "createdAt": "2025-10-20T10:00:00Z",
  "updatedAt": "2025-10-20T10:00:00Z"
}
```

**CQRS Implementation:**
- **Query**: `GetSupplierProductByIdQuery`
- **Handler**: `GetSupplierProductByIdQueryHandler`

---

#### GET /api/suppliers/{supplierId}/products
Get all products for a specific supplier

**Response:**
```json
{
  "supplierId": "SUP-000001",
  "supplierName": "ABC Supplies Co., Ltd.",
  "products": [
    {
      "id": "SP-000001",
      "productId": "PRD-0001",
      "productCode": "VEG001",
      "productName": "Cabbage",
      "unitPrice": 25.50,
      "currency": "THB",
      "isPreferred": true,
      "leadTimeDays": 2
    }
  ]
}
```

**CQRS Implementation:**
- **Query**: `GetProductsBySupplierQuery`
- **Handler**: `GetProductsBySupplierQueryHandler`

---

#### GET /api/products/{productId}/suppliers
Get all suppliers for a specific product

**Response:**
```json
{
  "productId": "PRD-0001",
  "productCode": "VEG001",
  "productName": "Cabbage",
  "suppliers": [
    {
      "id": "SP-000001",
      "supplierId": "SUP-000001",
      "supplierCode": "SUP001",
      "supplierName": "ABC Supplies Co., Ltd.",
      "unitPrice": 25.50,
      "currency": "THB",
      "isPreferred": true,
      "leadTimeDays": 2,
      "minOrderQty": 10.0
    },
    {
      "id": "SP-000002",
      "supplierId": "SUP-000002",
      "supplierCode": "SUP002",
      "supplierName": "XYZ Trading",
      "unitPrice": 26.00,
      "currency": "THB",
      "isPreferred": false,
      "leadTimeDays": 3,
      "minOrderQty": 20.0
    }
  ]
}
```

**CQRS Implementation:**
- **Query**: `GetSuppliersByProductQuery`
- **Handler**: `GetSuppliersByProductQueryHandler`

---

#### POST /api/supplier-products
Add product to supplier

**Request:**
```json
{
  "supplierId": "SUP-000001",
  "productId": "PRD-0001",
  "supplierProductCode": "ABC-VEG-001",
  "supplierProductName": "Fresh Cabbage",
  "uomId": "UOM-001",
  "unitPrice": 25.50,
  "currency": "THB",
  "minOrderQty": 10.0,
  "leadTimeDays": 2,
  "isPreferred": true,
  "effectiveFrom": "2025-10-20T00:00:00Z",
  "notes": "Best quality cabbage supplier"
}
```

**Response:**
```json
{
  "id": "SP-000001",
  "message": "Product added to supplier successfully"
}
```

**CQRS Implementation:**
- **Command**: `CreateSupplierProductCommand`
- **Handler**: `CreateSupplierProductCommandHandler`

**Permissions Required:** `supplier_products:create`

---

#### PUT /api/supplier-products/{id}
Update supplier-product mapping

**Request:**
```json
{
  "unitPrice": 26.00,
  "leadTimeDays": 1,
  "isPreferred": true
}
```

**Response:**
```json
{
  "id": "SP-000001",
  "message": "Supplier product updated successfully"
}
```

**CQRS Implementation:**
- **Command**: `UpdateSupplierProductCommand`
- **Handler**: `UpdateSupplierProductCommandHandler`

**Permissions Required:** `supplier_products:update`

---

#### DELETE /api/supplier-products/{id}
Remove product from supplier (soft delete)

**Response:**
```json
{
  "id": "SP-000001",
  "message": "Product removed from supplier successfully"
}
```

**CQRS Implementation:**
- **Command**: `DeleteSupplierProductCommand`
- **Handler**: `DeleteSupplierProductCommandHandler`

**Permissions Required:** `supplier_products:delete`

---

#### POST /api/supplier-products/{id}/set-preferred
Set a supplier-product as preferred

**Response:**
```json
{
  "id": "SP-000001",
  "message": "Supplier set as preferred for this product"
}
```

**CQRS Implementation:**
- **Command**: `SetPreferredSupplierCommand`
- **Handler**: `SetPreferredSupplierCommandHandler`

**Business Logic:**
- Automatically un-set other preferred suppliers for the same product
- Only one preferred supplier per product per UOM

---

## Implementation Plan

### Phase 1: Database Setup (Week 1)

**Tasks:**
1. Create database migration script for supplier enhancements
2. Create supplier_products table
3. Create key generation configuration
4. Create database triggers
5. Create database views
6. Create permission records
7. Assign permissions to Manager role
8. Test database schema

**Deliverables:**
- [ ] SQL script: `PCF-005-030000_0001-01-ddl-01.sql` (supplier_products table)
- [ ] SQL script: `PCF-005-030000_0001-01-ddl-02.sql` (ALTER supplier table)
- [ ] SQL script: `PCF-005-030000_0001-03-fnc-01.sql` (Views)
- [ ] SQL script: `PCF-005-030000_0001-04-trg-01.sql` (Triggers)
- [ ] SQL script: `PCF-005-030000_0001-05-dml-01.sql` (Permissions)
- [ ] Database migration tested

**Estimated Time:** 2-3 days

---

### Phase 2: Backend API - Domain Layer (Week 1-2)

**Tasks:**
1. Create Domain entities
   - `Supplier.cs`
   - `SupplierProduct.cs`
2. Create Repository interfaces
   - `ISupplierRepository.cs`
   - `ISupplierProductRepository.cs`
3. Define Domain events (if needed)

**File Structure:**
```
backend/PCF.Domain/
├── Entities/
│   ├── Supplier.cs
│   └── SupplierProduct.cs
└── Repositories/
    ├── ISupplierRepository.cs
    └── ISupplierProductRepository.cs
```

**Deliverables:**
- [ ] Domain entities created
- [ ] Repository interfaces defined
- [ ] Unit tests for domain logic

**Estimated Time:** 2 days

---

### Phase 3: Backend API - Infrastructure Layer (Week 2)

**Tasks:**
1. Create EF Core entity configurations
2. Implement repositories
3. Update DbContext
4. Create database migrations

**File Structure:**
```
backend/PCF.Infrastructure/
├── Persistence/
│   ├── Configurations/
│   │   ├── SupplierConfiguration.cs
│   │   └── SupplierProductConfiguration.cs
│   └── Repositories/
│       ├── SupplierRepository.cs
│       └── SupplierProductRepository.cs
└── Migrations/
    └── [Generated migration files]
```

**Deliverables:**
- [ ] EF Core configurations
- [ ] Repository implementations
- [ ] DbContext updated
- [ ] Migrations created and tested

**Estimated Time:** 2-3 days

---

### Phase 4: Backend API - Application Layer (Week 2-3)

**Tasks:**
1. Create DTOs
2. Create CQRS Commands
3. Create CQRS Queries
4. Implement Command Handlers
5. Implement Query Handlers
6. Add validation
7. Add error handling

**File Structure:**
```
backend/PCF.Application/
├── Suppliers/
│   ├── Commands/
│   │   ├── CreateSupplierCommand.cs
│   │   ├── UpdateSupplierCommand.cs
│   │   └── DeleteSupplierCommand.cs
│   ├── Queries/
│   │   ├── GetSuppliersQuery.cs
│   │   └── GetSupplierByIdQuery.cs
│   └── DTOs/
│       └── SupplierDto.cs
└── SupplierProducts/
    ├── Commands/
    │   ├── CreateSupplierProductCommand.cs
    │   ├── UpdateSupplierProductCommand.cs
    │   ├── DeleteSupplierProductCommand.cs
    │   └── SetPreferredSupplierCommand.cs
    ├── Queries/
    │   ├── GetSupplierProductsQuery.cs
    │   ├── GetProductsBySupplierQuery.cs
    │   └── GetSuppliersByProductQuery.cs
    └── DTOs/
        └── SupplierProductDto.cs
```

**Deliverables:**
- [ ] All DTOs created
- [ ] All Commands and Handlers implemented
- [ ] All Queries and Handlers implemented
- [ ] Validation added
- [ ] Unit tests written

**Estimated Time:** 4-5 days

---

### Phase 5: Backend API - API Endpoints (Week 3)

**Tasks:**
1. Create API endpoints
2. Add authentication middleware
3. Add authorization checks
4. Add API documentation (Swagger)
5. Test endpoints

**File Structure:**
```
backend/PCF.API/
└── Endpoints/
    ├── SupplierEndpoints.cs
    └── SupplierProductEndpoints.cs
```

**Deliverables:**
- [ ] All endpoints implemented
- [ ] Authentication working
- [ ] Authorization working
- [ ] Swagger documentation
- [ ] Integration tests

**Estimated Time:** 2-3 days

---

### Phase 6: Frontend - Back Office (Week 4-5)

**Tasks:**
1. Create Supplier management pages
   - Supplier list
   - Supplier detail/edit
   - Supplier creation
2. Create Supplier-Product mapping pages
   - Product selection
   - Price management
   - Preferred supplier setting
3. Add forms with validation
4. Add data tables
5. Integrate with backend APIs

**File Structure:**
```
frontend/apps/bo/src/app/(dashboard)/
├── suppliers/
│   ├── page.tsx                    # Supplier list
│   ├── [id]/
│   │   ├── page.tsx               # Supplier detail
│   │   └── edit/
│   │       └── page.tsx           # Edit supplier
│   ├── new/
│   │   └── page.tsx               # Create supplier
│   ├── components/
│   │   ├── SupplierTable.tsx
│   │   ├── SupplierForm.tsx
│   │   └── SupplierFilters.tsx
│   └── hooks/
│       └── useSuppliers.ts
└── supplier-products/
    ├── page.tsx                    # Supplier-products list
    ├── [id]/
    │   └── page.tsx               # Detail
    ├── components/
    │   ├── SupplierProductTable.tsx
    │   ├── SupplierProductForm.tsx
    │   └── ProductSupplierList.tsx
    └── hooks/
        └── useSupplierProducts.ts
```

**Deliverables:**
- [ ] Supplier CRUD pages
- [ ] Supplier-Product mapping pages
- [ ] Forms with validation
- [ ] Data tables with sorting/filtering
- [ ] API integration complete

**Estimated Time:** 5-7 days

---

### Phase 7: Testing & QA (Week 5-6)

**Tasks:**
1. Unit testing
2. Integration testing
3. E2E testing
4. Performance testing
5. Security testing
6. Bug fixes
7. User acceptance testing

**Deliverables:**
- [ ] All tests passing
- [ ] Performance acceptable
- [ ] Security validated
- [ ] Bugs fixed
- [ ] UAT completed

**Estimated Time:** 3-5 days

---

### Phase 8: Documentation & Deployment (Week 6)

**Tasks:**
1. Update API documentation
2. Create user guides
3. Create admin guides
4. Deploy to staging
5. Final testing
6. Deploy to production

**Deliverables:**
- [ ] Documentation complete
- [ ] User guides created
- [ ] Deployed to production
- [ ] Monitoring setup

**Estimated Time:** 2-3 days

---

## Testing Strategy

### 1. Unit Tests

**Backend:**
- Domain entity validation
- Command handler logic
- Query handler logic
- Repository operations

**Frontend:**
- Component rendering
- Form validation
- Hook behavior
- Utility functions

### 2. Integration Tests

- API endpoint responses
- Database operations
- Authentication/Authorization
- Data validation

### 3. E2E Tests

- Complete user workflows
- Supplier creation flow
- Product mapping flow
- Permission checks

### 4. Performance Tests

- List page load times
- Search performance
- Database query optimization
- API response times

---

## Security Considerations

### 1. Authentication
- All API endpoints require valid JWT token
- Token expiration: 60 minutes
- Refresh token support

### 2. Authorization
- Role-based access control (RBAC)
- Permission-based authorization
- Manager role has full supplier management access

### 3. Data Validation
- Input validation on both frontend and backend
- SQL injection prevention (parameterized queries)
- XSS prevention
- CSRF protection

### 4. Audit Trail
- Log all create/update/delete operations
- Track user who performed action
- Timestamp all operations

---

## Timeline Summary

| Phase | Duration | Status |
|-------|----------|--------|
| Phase 1: Database Setup | 2-3 days | ⚪ Not Started |
| Phase 2: Domain Layer | 2 days | ⚪ Not Started |
| Phase 3: Infrastructure Layer | 2-3 days | ⚪ Not Started |
| Phase 4: Application Layer | 4-5 days | ⚪ Not Started |
| Phase 5: API Endpoints | 2-3 days | ⚪ Not Started |
| Phase 6: Frontend (BO) | 5-7 days | ⚪ Not Started |
| Phase 7: Testing & QA | 3-5 days | ⚪ Not Started |
| Phase 8: Documentation | 2-3 days | ⚪ Not Started |
| **Total** | **22-31 days** | **~4-6 weeks** |

---

## Next Steps

1. **Immediate (This Week)**
   - [ ] Review and approve database design
   - [ ] Create database migration scripts
   - [ ] Set up development environment

2. **Short-term (Next Week)**
   - [ ] Implement backend domain and infrastructure layers
   - [ ] Create API endpoints
   - [ ] Begin frontend development

3. **Mid-term (Week 3-4)**
   - [ ] Complete frontend implementation
   - [ ] Integration testing
   - [ ] User acceptance testing

4. **Long-term (Week 5-6)**
   - [ ] Final testing and bug fixes
   - [ ] Documentation
   - [ ] Production deployment

---

## Related Documentation

- [CLAUDE.md](../CLAUDE.md) - Architecture requirements
- [DATABASE.md](../DATABASE.md) - Database configuration
- [AUTHENTICATION.md](../AUTHENTICATION.md) - Auth system
- [DEVELOPMENT.md](../DEVELOPMENT.md) - Development guide
- [TECHNICAL.md](../TECHNICAL.md) - Technical details
