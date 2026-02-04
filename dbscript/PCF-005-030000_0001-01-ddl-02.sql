-- PCF-005-030000_0001-01-ddl-02.sql
-- Description: Enhance supplier table with additional contact and business information
-- Author: System
-- Date: 2025-10-20
-- Dependencies: supplier table, users table

BEGIN;

-- Add new columns to supplier table
DO $$
BEGIN
    -- Add columns if they don't exist
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='supplier' AND column_name='contact_person') THEN
        ALTER TABLE supplier ADD COLUMN contact_person VARCHAR(256);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='supplier' AND column_name='contact_phone') THEN
        ALTER TABLE supplier ADD COLUMN contact_phone VARCHAR(64);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='supplier' AND column_name='contact_email') THEN
        ALTER TABLE supplier ADD COLUMN contact_email VARCHAR(256);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='supplier' AND column_name='address') THEN
        ALTER TABLE supplier ADD COLUMN address TEXT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='supplier' AND column_name='tax_id') THEN
        ALTER TABLE supplier ADD COLUMN tax_id VARCHAR(64);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='supplier' AND column_name='payment_terms') THEN
        ALTER TABLE supplier ADD COLUMN payment_terms VARCHAR(64);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='supplier' AND column_name='currency') THEN
        ALTER TABLE supplier ADD COLUMN currency VARCHAR(8) DEFAULT 'THB';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='supplier' AND column_name='notes') THEN
        ALTER TABLE supplier ADD COLUMN notes TEXT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='supplier' AND column_name='rating') THEN
        ALTER TABLE supplier ADD COLUMN rating DECIMAL(3,2);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='supplier' AND column_name='created_by') THEN
        ALTER TABLE supplier ADD COLUMN created_by VARCHAR(64);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='supplier' AND column_name='updated_by') THEN
        ALTER TABLE supplier ADD COLUMN updated_by VARCHAR(64);
    END IF;
END $$;

-- Add foreign key constraints for audit fields
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.table_constraints WHERE constraint_name='supplier_created_by_fk') THEN
        ALTER TABLE supplier ADD CONSTRAINT supplier_created_by_fk FOREIGN KEY (created_by) REFERENCES users(id);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.table_constraints WHERE constraint_name='supplier_updated_by_fk') THEN
        ALTER TABLE supplier ADD CONSTRAINT supplier_updated_by_fk FOREIGN KEY (updated_by) REFERENCES users(id);
    END IF;
END $$;

-- Add check constraint for rating
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.table_constraints WHERE constraint_name='supplier_rating_check') THEN
        ALTER TABLE supplier ADD CONSTRAINT supplier_rating_check CHECK (rating IS NULL OR (rating >= 0.00 AND rating <= 5.00));
    END IF;
END $$;

-- Create indexes for better performance
CREATE INDEX IF NOT EXISTS idx_supplier_contact_email ON supplier(contact_email);
CREATE INDEX IF NOT EXISTS idx_supplier_active ON supplier(active);
CREATE INDEX IF NOT EXISTS idx_supplier_rating ON supplier(rating);
CREATE INDEX IF NOT EXISTS idx_supplier_created_by ON supplier(created_by);
CREATE INDEX IF NOT EXISTS idx_supplier_updated_by ON supplier(updated_by);

-- Add comments for new columns
COMMENT ON COLUMN supplier.contact_person IS 'Contact person name at supplier';
COMMENT ON COLUMN supplier.contact_phone IS 'Contact phone number';
COMMENT ON COLUMN supplier.contact_email IS 'Contact email address';
COMMENT ON COLUMN supplier.address IS 'Supplier physical address';
COMMENT ON COLUMN supplier.tax_id IS 'Tax identification number';
COMMENT ON COLUMN supplier.payment_terms IS 'Payment terms (e.g., NET30, COD, NET15)';
COMMENT ON COLUMN supplier.currency IS 'Default currency for this supplier (default THB)';
COMMENT ON COLUMN supplier.notes IS 'Additional notes about this supplier';
COMMENT ON COLUMN supplier.rating IS 'Supplier rating from 0.00 to 5.00';
COMMENT ON COLUMN supplier.created_by IS 'User who created this supplier record';
COMMENT ON COLUMN supplier.updated_by IS 'User who last updated this supplier record';

COMMIT;
