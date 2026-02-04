-- PCF-005-030000_0001-01-ddl-01.sql
-- Description: Create supplier_products table for managing product-supplier relationships
-- Author: System
-- Date: 2025-10-20
-- Dependencies: supplier table, product table, uom table, users table

BEGIN;

-- Create supplier_products table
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

-- Create indexes for better performance
CREATE INDEX idx_supplier_products_supplier ON supplier_products(supplier_id);
CREATE INDEX idx_supplier_products_product ON supplier_products(product_id);
CREATE INDEX idx_supplier_products_preferred ON supplier_products(is_preferred, active);
CREATE INDEX idx_supplier_products_active ON supplier_products(active);
CREATE INDEX idx_supplier_products_effective ON supplier_products(effective_from, effective_to);
CREATE INDEX idx_supplier_products_created_by ON supplier_products(created_by);
CREATE INDEX idx_supplier_products_updated_by ON supplier_products(updated_by);

-- Add comments
COMMENT ON TABLE supplier_products IS 'Mapping between suppliers and products with pricing and lead time information';
COMMENT ON COLUMN supplier_products.id IS 'Primary key';
COMMENT ON COLUMN supplier_products.supplier_id IS 'Foreign key to supplier table';
COMMENT ON COLUMN supplier_products.product_id IS 'Foreign key to product table';
COMMENT ON COLUMN supplier_products.supplier_product_code IS 'Supplier''s code for this product';
COMMENT ON COLUMN supplier_products.supplier_product_name IS 'Supplier''s name for this product';
COMMENT ON COLUMN supplier_products.uom_id IS 'Unit of measure for pricing';
COMMENT ON COLUMN supplier_products.unit_price IS 'Price per unit';
COMMENT ON COLUMN supplier_products.currency IS 'Currency code (default THB)';
COMMENT ON COLUMN supplier_products.min_order_qty IS 'Minimum order quantity';
COMMENT ON COLUMN supplier_products.lead_time_days IS 'Lead time in days for delivery';
COMMENT ON COLUMN supplier_products.is_preferred IS 'Whether this is the preferred supplier for this product';
COMMENT ON COLUMN supplier_products.active IS 'Whether this mapping is currently active';
COMMENT ON COLUMN supplier_products.effective_from IS 'Start date of this price/mapping';
COMMENT ON COLUMN supplier_products.effective_to IS 'End date of this price/mapping (null = no end)';
COMMENT ON COLUMN supplier_products.notes IS 'Additional notes about this supplier-product relationship';
COMMENT ON COLUMN supplier_products.created_by IS 'User who created this record';
COMMENT ON COLUMN supplier_products.updated_by IS 'User who last updated this record';
COMMENT ON COLUMN supplier_products.created_at IS 'Creation timestamp';
COMMENT ON COLUMN supplier_products.updated_at IS 'Last update timestamp';

COMMIT;
