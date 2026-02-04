# Supplier Management Implementation Guide

**ไฟล์นี้บันทึกขั้นตอนทั้งหมดในการพัฒนา Supplier Management Feature ตั้งแต่ Database ถึง Frontend**

**วัตถุประสงค์**: ใช้เป็นแนวทางในการพัฒนา Feature อื่นๆ ในระบบ ProcureFresh

**วันที่สร้าง**: 2025-10-21

---

## Table of Contents

1. [Phase 1: Database Setup](#phase-1-database-setup)
2. [Phase 2: Domain Layer](#phase-2-domain-layer)
3. [Phase 3: Infrastructure Layer](#phase-3-infrastructure-layer)
4. [Phase 4: Application Layer (CQRS)](#phase-4-application-layer-cqrs)
5. [Phase 5: API Layer](#phase-5-api-layer)
6. [Phase 6: Frontend Layer](#phase-6-frontend-layer)
7. [Testing & Verification](#testing--verification)
8. [Troubleshooting](#troubleshooting)

---

## Phase 1: Database Setup

### 1.1 สร้าง Database Migration Scripts

**โฟลเดอร์**: `/dbscript/`

**Naming Convention**:
```
PCF-{version}-{component}-{type}-{sequence}.sql

Types:
- ddl: Data Definition Language (CREATE, ALTER, DROP)
- dml: Data Manipulation Language (INSERT, UPDATE, DELETE)
- fnc: Functions and Views
- trg: Triggers
- dcl: Data Control Language (GRANT, REVOKE)

Example: PCF-005-030000_0001-01-ddl-01.sql
```

### 1.2 สร้างตาราง (DDL)

**ไฟล์ที่ 1**: `PCF-005-030000_0001-01-ddl-01.sql` - สร้างตาราง supplier_products

```sql
BEGIN;

-- สร้างตาราง supplier_products
CREATE TABLE IF NOT EXISTS supplier_products (
    id VARCHAR(64) NOT NULL,
    supplier_id VARCHAR(64) NOT NULL,
    product_id VARCHAR(64) NOT NULL,
    supplier_product_code VARCHAR(64),
    supplier_product_name VARCHAR(256),
    uom_id VARCHAR(64) NOT NULL,
    unit_price NUMERIC(18,4),
    currency VARCHAR(8) DEFAULT 'THB',
    min_order_qty NUMERIC(18,3),
    lead_time_days INTEGER,
    is_preferred BOOLEAN DEFAULT false,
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
    CONSTRAINT supplier_products_unique UNIQUE (supplier_id, product_id, uom_id, effective_from)
);

-- สร้าง indexes
CREATE INDEX IF NOT EXISTS idx_supplier_products_supplier_id ON supplier_products(supplier_id);
CREATE INDEX IF NOT EXISTS idx_supplier_products_product_id ON supplier_products(product_id);
CREATE INDEX IF NOT EXISTS idx_supplier_products_uom_id ON supplier_products(uom_id);
CREATE INDEX IF NOT EXISTS idx_supplier_products_active ON supplier_products(active);
CREATE INDEX IF NOT EXISTS idx_supplier_products_is_preferred ON supplier_products(is_preferred);
CREATE INDEX IF NOT EXISTS idx_supplier_products_effective_from ON supplier_products(effective_from);

-- เพิ่ม comments
COMMENT ON TABLE supplier_products IS 'Junction table linking suppliers to products with pricing and terms';
COMMENT ON COLUMN supplier_products.supplier_product_code IS 'Supplier specific product code';
COMMENT ON COLUMN supplier_products.unit_price IS 'Price per unit in specified currency';
COMMENT ON COLUMN supplier_products.min_order_qty IS 'Minimum order quantity';
COMMENT ON COLUMN supplier_products.lead_time_days IS 'Lead time in days';
COMMENT ON COLUMN supplier_products.is_preferred IS 'Whether this is the preferred supplier for this product';
COMMENT ON COLUMN supplier_products.effective_from IS 'Start date for this pricing/terms';
COMMENT ON COLUMN supplier_products.effective_to IS 'End date for this pricing/terms (NULL = current)';

COMMIT;
```

**ไฟล์ที่ 2**: `PCF-005-030000_0001-01-ddl-02.sql` - เพิ่มคอลัมน์ใน supplier table

```sql
BEGIN;

-- เพิ่มคอลัมน์ใหม่ให้ตาราง supplier
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name='supplier' AND column_name='contact_person') THEN
        ALTER TABLE supplier ADD COLUMN contact_person VARCHAR(256);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name='supplier' AND column_name='contact_phone') THEN
        ALTER TABLE supplier ADD COLUMN contact_phone VARCHAR(64);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name='supplier' AND column_name='contact_email') THEN
        ALTER TABLE supplier ADD COLUMN contact_email VARCHAR(256);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name='supplier' AND column_name='address') THEN
        ALTER TABLE supplier ADD COLUMN address TEXT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name='supplier' AND column_name='tax_id') THEN
        ALTER TABLE supplier ADD COLUMN tax_id VARCHAR(64);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name='supplier' AND column_name='payment_terms') THEN
        ALTER TABLE supplier ADD COLUMN payment_terms VARCHAR(64);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name='supplier' AND column_name='currency') THEN
        ALTER TABLE supplier ADD COLUMN currency VARCHAR(8) DEFAULT 'THB';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name='supplier' AND column_name='notes') THEN
        ALTER TABLE supplier ADD COLUMN notes TEXT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name='supplier' AND column_name='rating') THEN
        ALTER TABLE supplier ADD COLUMN rating DECIMAL(3,2);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name='supplier' AND column_name='created_by') THEN
        ALTER TABLE supplier ADD COLUMN created_by VARCHAR(64);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name='supplier' AND column_name='updated_by') THEN
        ALTER TABLE supplier ADD COLUMN updated_by VARCHAR(64);
    END IF;
END $$;

-- เพิ่ม foreign key constraints
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.table_constraints
                   WHERE constraint_name='supplier_created_by_fk') THEN
        ALTER TABLE supplier ADD CONSTRAINT supplier_created_by_fk
            FOREIGN KEY (created_by) REFERENCES users(id);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.table_constraints
                   WHERE constraint_name='supplier_updated_by_fk') THEN
        ALTER TABLE supplier ADD CONSTRAINT supplier_updated_by_fk
            FOREIGN KEY (updated_by) REFERENCES users(id);
    END IF;
END $$;

-- เพิ่ม check constraint สำหรับ rating
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.table_constraints
                   WHERE constraint_name='supplier_rating_check') THEN
        ALTER TABLE supplier ADD CONSTRAINT supplier_rating_check
            CHECK (rating IS NULL OR (rating >= 0.00 AND rating <= 5.00));
    END IF;
END $$;

-- สร้าง indexes
CREATE INDEX IF NOT EXISTS idx_supplier_contact_email ON supplier(contact_email);
CREATE INDEX IF NOT EXISTS idx_supplier_active ON supplier(active);
CREATE INDEX IF NOT EXISTS idx_supplier_rating ON supplier(rating);
CREATE INDEX IF NOT EXISTS idx_supplier_created_by ON supplier(created_by);
CREATE INDEX IF NOT EXISTS idx_supplier_updated_by ON supplier(updated_by);

-- เพิ่ม comments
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
```

### 1.3 สร้าง Views และ Functions (FNC)

**ไฟล์**: `PCF-005-030000_0001-03-fnc-01.sql`

```sql
BEGIN;

-- ============================================================================
-- View: v_active_supplier_products
-- แสดง supplier products ที่ active และอยู่ในช่วงวันที่ที่มีผล
-- ============================================================================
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
    sp.effective_to,
    sp.notes,
    sp.created_at,
    sp.updated_at
FROM supplier_products sp
JOIN supplier s ON sp.supplier_id = s.id
JOIN product p ON sp.product_id = p.id
JOIN uom u ON sp.uom_id = u.id
WHERE sp.active = true
  AND s.active = true
  AND p.active = true
  AND sp.effective_from <= CURRENT_TIMESTAMP
  AND (sp.effective_to IS NULL OR sp.effective_to >= CURRENT_TIMESTAMP);

COMMENT ON VIEW v_active_supplier_products IS
'Active supplier-product relationships with current effective dates';

-- ============================================================================
-- View: v_preferred_suppliers
-- แสดงรายการ preferred suppliers สำหรับแต่ละ product
-- ============================================================================
CREATE OR REPLACE VIEW v_preferred_suppliers AS
SELECT
    sp.product_id,
    p.code AS product_code,
    p.name AS product_name,
    sp.supplier_id,
    s.code AS supplier_code,
    s.name AS supplier_name,
    sp.unit_price,
    sp.currency,
    sp.min_order_qty,
    sp.lead_time_days,
    sp.effective_from,
    sp.effective_to
FROM supplier_products sp
JOIN supplier s ON sp.supplier_id = s.id
JOIN product p ON sp.product_id = p.id
WHERE sp.active = true
  AND sp.is_preferred = true
  AND s.active = true
  AND p.active = true
  AND sp.effective_from <= CURRENT_TIMESTAMP
  AND (sp.effective_to IS NULL OR sp.effective_to >= CURRENT_TIMESTAMP);

COMMENT ON VIEW v_preferred_suppliers IS
'Preferred suppliers for each product with current pricing';

-- ============================================================================
-- View: v_supplier_summary
-- สรุปข้อมูล supplier พร้อมจำนวน products
-- ============================================================================
CREATE OR REPLACE VIEW v_supplier_summary AS
SELECT
    s.id,
    s.code,
    s.name,
    s.contact_person,
    s.contact_email,
    s.rating,
    s.active,
    COUNT(DISTINCT sp.product_id) AS product_count,
    COUNT(DISTINCT CASE WHEN sp.is_preferred THEN sp.product_id END) AS preferred_product_count
FROM supplier s
LEFT JOIN supplier_products sp ON s.id = sp.supplier_id AND sp.active = true
WHERE s.active = true
GROUP BY s.id, s.code, s.name, s.contact_person, s.contact_email, s.rating, s.active;

COMMENT ON VIEW v_supplier_summary IS
'Supplier summary with product counts';

-- ============================================================================
-- View: v_product_suppliers_comparison
-- เปรียบเทียบราคาและเงื่อนไขจาก suppliers ต่างๆ สำหรับแต่ละ product
-- ============================================================================
CREATE OR REPLACE VIEW v_product_suppliers_comparison AS
SELECT
    p.id AS product_id,
    p.code AS product_code,
    p.name AS product_name,
    sp.uom_id,
    u.code AS uom_code,
    u.name AS uom_name,
    s.id AS supplier_id,
    s.code AS supplier_code,
    s.name AS supplier_name,
    sp.unit_price,
    sp.currency,
    sp.min_order_qty,
    sp.lead_time_days,
    sp.is_preferred,
    s.rating AS supplier_rating,
    RANK() OVER (PARTITION BY p.id, sp.uom_id ORDER BY sp.unit_price ASC) AS price_rank
FROM product p
JOIN supplier_products sp ON p.id = sp.product_id
JOIN supplier s ON sp.supplier_id = s.id
JOIN uom u ON sp.uom_id = u.id
WHERE p.active = true
  AND sp.active = true
  AND s.active = true
  AND sp.effective_from <= CURRENT_TIMESTAMP
  AND (sp.effective_to IS NULL OR sp.effective_to >= CURRENT_TIMESTAMP);

COMMENT ON VIEW v_product_suppliers_comparison IS
'Compare suppliers for each product with price ranking';

-- ============================================================================
-- Function: get_preferred_supplier
-- คืนค่า preferred supplier สำหรับ product ที่กำหนด
-- ============================================================================
CREATE OR REPLACE FUNCTION get_preferred_supplier(
    p_product_id VARCHAR(64),
    p_uom_id VARCHAR(64) DEFAULT NULL,
    p_effective_date TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
)
RETURNS TABLE (
    supplier_id VARCHAR(64),
    supplier_code VARCHAR(64),
    supplier_name VARCHAR(256),
    unit_price NUMERIC(18,4),
    currency VARCHAR(8),
    min_order_qty NUMERIC(18,3),
    lead_time_days INTEGER
) AS $$
BEGIN
    RETURN QUERY
    SELECT
        sp.supplier_id,
        s.code AS supplier_code,
        s.name AS supplier_name,
        sp.unit_price,
        sp.currency,
        sp.min_order_qty,
        sp.lead_time_days
    FROM supplier_products sp
    JOIN supplier s ON sp.supplier_id = s.id
    WHERE sp.product_id = p_product_id
      AND (p_uom_id IS NULL OR sp.uom_id = p_uom_id)
      AND sp.active = true
      AND sp.is_preferred = true
      AND s.active = true
      AND sp.effective_from <= p_effective_date
      AND (sp.effective_to IS NULL OR sp.effective_to >= p_effective_date)
    ORDER BY sp.unit_price ASC
    LIMIT 1;
END;
$$ LANGUAGE plpgsql;

COMMENT ON FUNCTION get_preferred_supplier IS
'Get preferred supplier for a product with optional UOM filter';

-- ============================================================================
-- Function: get_cheapest_supplier
-- คืนค่า supplier ที่มีราคาถูกที่สุดสำหรับ product ที่กำหนด
-- ============================================================================
CREATE OR REPLACE FUNCTION get_cheapest_supplier(
    p_product_id VARCHAR(64),
    p_uom_id VARCHAR(64) DEFAULT NULL,
    p_effective_date TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
)
RETURNS TABLE (
    supplier_id VARCHAR(64),
    supplier_code VARCHAR(64),
    supplier_name VARCHAR(256),
    unit_price NUMERIC(18,4),
    currency VARCHAR(8),
    min_order_qty NUMERIC(18,3),
    lead_time_days INTEGER,
    is_preferred BOOLEAN,
    supplier_rating DECIMAL(3,2)
) AS $$
BEGIN
    RETURN QUERY
    SELECT
        sp.supplier_id,
        s.code AS supplier_code,
        s.name AS supplier_name,
        sp.unit_price,
        sp.currency,
        sp.min_order_qty,
        sp.lead_time_days,
        sp.is_preferred,
        s.rating AS supplier_rating
    FROM supplier_products sp
    JOIN supplier s ON sp.supplier_id = s.id
    WHERE sp.product_id = p_product_id
      AND (p_uom_id IS NULL OR sp.uom_id = p_uom_id)
      AND sp.active = true
      AND s.active = true
      AND sp.unit_price IS NOT NULL
      AND sp.effective_from <= p_effective_date
      AND (sp.effective_to IS NULL OR sp.effective_to >= p_effective_date)
    ORDER BY sp.unit_price ASC, s.rating DESC NULLS LAST
    LIMIT 1;
END;
$$ LANGUAGE plpgsql;

COMMENT ON FUNCTION get_cheapest_supplier IS
'Get cheapest supplier for a product, considering rating as secondary sort';

COMMIT;
```

### 1.4 สร้าง Triggers (TRG)

**ไฟล์**: `PCF-005-030000_0001-04-trg-01.sql`

```sql
BEGIN;

-- ============================================================================
-- Trigger: Update timestamp สำหรับ supplier_products
-- ใช้ function set_updated_at() ที่มีอยู่แล้วในระบบ
-- ============================================================================
-- Note: supplier_products ใช้ parent-child key generation ผ่าน key_config_child
-- ID จะถูก generate อัตโนมัติโดย trigger จาก key_config_child configuration
-- ไม่ต้องสร้าง manual trigger สำหรับ ID generation

DROP TRIGGER IF EXISTS trigger_update_supplier_products_timestamp ON supplier_products;
CREATE TRIGGER trigger_update_supplier_products_timestamp
    BEFORE UPDATE ON supplier_products
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();

COMMENT ON TRIGGER trigger_update_supplier_products_timestamp ON supplier_products IS
'Automatically update updated_at timestamp on record modification';

-- ============================================================================
-- Trigger: Enforce single preferred supplier per product/uom combination
-- ตรวจสอบให้มี preferred supplier เพียง 1 รายต่อ product-uom ในช่วงเวลาเดียวกัน
-- ============================================================================
CREATE OR REPLACE FUNCTION enforce_single_preferred_supplier()
RETURNS TRIGGER AS $$
BEGIN
    -- ถ้าไม่ได้ตั้งเป็น preferred ก็ไม่ต้องตรวจสอบ
    IF NEW.is_preferred = FALSE THEN
        RETURN NEW;
    END IF;

    -- ตรวจสอบว่ามี preferred supplier อื่นอยู่แล้วหรือไม่
    -- สำหรับ product-uom เดียวกันในช่วงเวลาที่ทับซ้อนกัน
    IF EXISTS (
        SELECT 1
        FROM supplier_products sp
        WHERE sp.product_id = NEW.product_id
          AND sp.uom_id = NEW.uom_id
          AND sp.is_preferred = TRUE
          AND sp.active = TRUE
          AND sp.id != COALESCE(NEW.id, '')
          -- ตรวจสอบช่วงเวลาที่ทับซ้อนกัน
          AND (
              -- กรณี NEW ไม่มี effective_to (ไม่มีวันสิ้นสุด)
              (NEW.effective_to IS NULL AND
               (sp.effective_to IS NULL OR sp.effective_to >= NEW.effective_from))
              OR
              -- กรณี NEW มี effective_to
              (NEW.effective_to IS NOT NULL AND
               sp.effective_from <= NEW.effective_to AND
               (sp.effective_to IS NULL OR sp.effective_to >= NEW.effective_from))
          )
    ) THEN
        RAISE EXCEPTION 'Cannot set as preferred: Another preferred supplier already exists for this product-UOM combination in the overlapping time period';
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trigger_enforce_single_preferred_supplier ON supplier_products;
CREATE TRIGGER trigger_enforce_single_preferred_supplier
    BEFORE INSERT OR UPDATE ON supplier_products
    FOR EACH ROW
    EXECUTE FUNCTION enforce_single_preferred_supplier();

COMMENT ON FUNCTION enforce_single_preferred_supplier IS
'Ensure only one preferred supplier per product-UOM in overlapping time periods';

-- ============================================================================
-- Trigger: Validate effective date ranges
-- ตรวจสอบว่า effective_from ต้องมาก่อน effective_to
-- ============================================================================
CREATE OR REPLACE FUNCTION validate_supplier_product_dates()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.effective_to IS NOT NULL AND NEW.effective_from >= NEW.effective_to THEN
        RAISE EXCEPTION 'effective_from must be before effective_to';
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trigger_validate_supplier_product_dates ON supplier_products;
CREATE TRIGGER trigger_validate_supplier_product_dates
    BEFORE INSERT OR UPDATE ON supplier_products
    FOR EACH ROW
    EXECUTE FUNCTION validate_supplier_product_dates();

COMMENT ON FUNCTION validate_supplier_product_dates IS
'Validate that effective_from is before effective_to';

COMMIT;
```

### 1.5 Insert Permissions และ Key Configuration (DML)

**ไฟล์**: `PCF-005-030000_0001-05-dml-01.sql`

```sql
BEGIN;

-- ============================================================================
-- Insert Permissions สำหรับ Supplier Management
-- ============================================================================
INSERT INTO permissions (resource, action, description)
VALUES
    -- Supplier permissions
    ('suppliers', 'create', 'สร้าง Supplier ใหม่'),
    ('suppliers', 'read', 'ดูข้อมูล Supplier'),
    ('suppliers', 'update', 'แก้ไขข้อมูล Supplier'),
    ('suppliers', 'delete', 'ลบ Supplier'),
    ('suppliers', 'export', 'Export ข้อมูล Supplier'),

    -- Supplier Product permissions
    ('supplier_products', 'create', 'เพิ่มสินค้าให้ Supplier'),
    ('supplier_products', 'read', 'ดูข้อมูลสินค้าของ Supplier'),
    ('supplier_products', 'update', 'แก้ไขข้อมูลสินค้าของ Supplier'),
    ('supplier_products', 'delete', 'ลบสินค้าของ Supplier'),
    ('supplier_products', 'manage_preferred', 'จัดการ Preferred Supplier'),
    ('supplier_products', 'view_pricing', 'ดูราคาสินค้าจาก Supplier')
ON CONFLICT (resource, action) DO UPDATE
SET description = EXCLUDED.description;

-- ============================================================================
-- Insert Key Configuration สำหรับ Supplier และ SupplierProducts
-- ============================================================================

-- Supplier (Parent Table) - ใช้ key_config
INSERT INTO key_config (
    key_table,
    key_column,
    prefix,
    separator,
    run_size,
    reset_by,
    active
) VALUES (
    'supplier',           -- key_table
    'id',                -- key_column
    'SUP',               -- prefix
    '-',                 -- separator
    6,                   -- run_size (6 หลัก: SUP-000001)
    'none',              -- reset_by (ไม่ reset)
    true                 -- active
)
ON CONFLICT (key_table) DO UPDATE
SET key_column = EXCLUDED.key_column,
    prefix = EXCLUDED.prefix,
    separator = EXCLUDED.separator,
    run_size = EXCLUDED.run_size,
    reset_by = EXCLUDED.reset_by,
    active = EXCLUDED.active;

-- Supplier Products (Child Table) - ใช้ key_config_child
INSERT INTO key_config_child (
    parent_table,
    child_table,
    parent_key_column,
    child_key_column,
    child_parent_key_column,
    runno_size,
    separator,
    active
) VALUES (
    'supplier',              -- parent_table
    'supplier_products',     -- child_table
    'id',                   -- parent_key_column
    'id',                   -- child_key_column
    'supplier_id',          -- child_parent_key_column
    4,                      -- runno_size (4 หลัก: SUP-000001-0001)
    '-',                    -- separator
    true                    -- active
)
ON CONFLICT (parent_table, child_table) DO UPDATE
SET parent_key_column = EXCLUDED.parent_key_column,
    child_key_column = EXCLUDED.child_key_column,
    child_parent_key_column = EXCLUDED.child_parent_key_column,
    runno_size = EXCLUDED.runno_size,
    separator = EXCLUDED.separator,
    active = EXCLUDED.active;

COMMIT;

-- ============================================================================
-- ตัวอย่างการใช้งาน Key Generation
-- ============================================================================
/*
-- Supplier ID จะถูก generate เป็น: SUP-000001, SUP-000002, ...
INSERT INTO supplier (code, name)
VALUES ('ABC', 'ABC Supplies Co.');

-- Supplier Product ID จะถูก generate เป็น: SUP-000001-0001, SUP-000001-0002, ...
INSERT INTO supplier_products (supplier_id, product_id, uom_id, unit_price)
VALUES ('SUP-000001', 'PRD-000001', 'UOM-001', 150.00);
*/
```

### 1.6 การ Execute Scripts

**สร้าง Shell Script สำหรับ run migrations:**

`/scripts/run-all-supplier-migrations.sh`:
```bash
#!/bin/bash

# Load environment variables
if [ -f .env ]; then
    export $(cat .env | grep -v '^#' | xargs)
fi

SCRIPTS=(
    "dbscript/PCF-005-030000_0001-01-ddl-01.sql"
    "dbscript/PCF-005-030000_0001-01-ddl-02.sql"
    "dbscript/PCF-005-030000_0001-03-fnc-01.sql"
    "dbscript/PCF-005-030000_0001-04-trg-01.sql"
    "dbscript/PCF-005-030000_0001-05-dml-01.sql"
)

echo "Running Supplier Management migrations..."

for script in "${SCRIPTS[@]}"; do
    echo "Executing: $script"
    PGPASSWORD="$DB_PASSWORD" /opt/homebrew/opt/libpq/bin/psql \
        -h "$DB_HOST" \
        -p "$DB_PORT" \
        -U "$DB_USER" \
        -d "$DB_NAME" \
        -f "$script"

    if [ $? -eq 0 ]; then
        echo "✓ $script completed successfully"
    else
        echo "✗ $script failed"
        exit 1
    fi
done

echo "All migrations completed successfully!"
```

**Execute:**
```bash
chmod +x scripts/run-all-supplier-migrations.sh
./scripts/run-all-supplier-migrations.sh
```

---

## Phase 2: Domain Layer

### 2.1 สร้าง Domain Entities

**โฟลเดอร์**: `/backend/PCF.Domain/Entities/Master/`

#### 2.1.1 Supplier Entity

**ไฟล์**: `Supplier.cs`

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using PCF.Domain.Common;

namespace PCF.Domain.Entities.Master;

/// <summary>
/// Supplier entity - represents a supplier/vendor in the system
/// </summary>
[Table("supplier")]
public class Supplier : BaseAuditableEntity
{
    [Column("code")]
    [MaxLength(64)]
    [Required]
    public string Code { get; set; } = null!;

    [Column("name")]
    [MaxLength(256)]
    [Required]
    public string Name { get; set; } = null!;

    [Column("contact_person")]
    [MaxLength(256)]
    public string? ContactPerson { get; set; }

    [Column("contact_phone")]
    [MaxLength(64)]
    public string? ContactPhone { get; set; }

    [Column("contact_email")]
    [MaxLength(256)]
    public string? ContactEmail { get; set; }

    [Column("address")]
    public string? Address { get; set; }

    [Column("tax_id")]
    [MaxLength(64)]
    public string? TaxId { get; set; }

    [Column("payment_terms")]
    [MaxLength(64)]
    public string? PaymentTerms { get; set; }

    [Column("currency")]
    [MaxLength(8)]
    public string Currency { get; set; } = "THB";

    [Column("notes")]
    public string? Notes { get; set; }

    [Column("rating", TypeName = "decimal(3,2)")]
    public decimal? Rating { get; set; }

    [Column("created_by")]
    [MaxLength(64)]
    public string? CreatedBy { get; set; }

    [Column("updated_by")]
    [MaxLength(64)]
    public string? UpdatedBy { get; set; }

    // Navigation properties
    public virtual ICollection<Orders.PurchaseOrder> PurchaseOrders { get; set; }
        = new List<Orders.PurchaseOrder>();

    public virtual ICollection<SupplierProduct> SupplierProducts { get; set; }
        = new List<SupplierProduct>();
}
```

**หมายเหตุสำคัญ:**
- ใช้ `= null!` สำหรับ fields ที่ database generate (Id, Required fields)
- **ห้ามใช้** `= string.Empty` เพราะจะทำให้ EF Core include field ใน INSERT
- ใช้ `Column` attribute กำหนด column name และ type ให้ตรงกับ database
- Decimal fields ใช้ `TypeName` parameter: `[Column("rating", TypeName = "decimal(3,2)")]`

#### 2.1.2 SupplierProduct Entity

**ไฟล์**: `SupplierProduct.cs`

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using PCF.Domain.Common;

namespace PCF.Domain.Entities.Master;

/// <summary>
/// SupplierProduct entity - represents the relationship between supplier and product
/// with pricing and delivery information
/// </summary>
[Table("supplier_products")]
public class SupplierProduct : BaseAuditableEntity
{
    [Column("supplier_id")]
    [Required]
    [MaxLength(64)]
    public string SupplierId { get; set; } = null!;

    [Column("product_id")]
    [Required]
    [MaxLength(64)]
    public string ProductId { get; set; } = null!;

    [Column("supplier_product_code")]
    [MaxLength(64)]
    public string? SupplierProductCode { get; set; }

    [Column("supplier_product_name")]
    [MaxLength(256)]
    public string? SupplierProductName { get; set; }

    [Column("uom_id")]
    [Required]
    [MaxLength(64)]
    public string UomId { get; set; } = null!;

    [Column("unit_price", TypeName = "numeric(18,4)")]
    public decimal? UnitPrice { get; set; }

    [Column("currency")]
    [MaxLength(8)]
    public string Currency { get; set; } = "THB";

    [Column("min_order_qty", TypeName = "numeric(18,3)")]
    public decimal? MinOrderQty { get; set; }

    [Column("lead_time_days")]
    public int? LeadTimeDays { get; set; }

    [Column("is_preferred")]
    public bool IsPreferred { get; set; } = false;

    [Column("effective_from")]
    [Required]
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;

    [Column("effective_to")]
    public DateTime? EffectiveTo { get; set; }

    [Column("notes")]
    public string? Notes { get; set; }

    [Column("created_by")]
    [MaxLength(64)]
    public string? CreatedBy { get; set; }

    [Column("updated_by")]
    [MaxLength(64)]
    public string? UpdatedBy { get; set; }

    // Navigation properties
    [ForeignKey(nameof(SupplierId))]
    public virtual Supplier Supplier { get; set; } = null!;

    [ForeignKey(nameof(ProductId))]
    public virtual Inventory.Product Product { get; set; } = null!;

    [ForeignKey(nameof(UomId))]
    public virtual UOM Uom { get; set; } = null!;
}
```

### 2.2 สร้าง Repository Interfaces

**โฟลเดอร์**: `/backend/PCF.Domain/Repositories/`

#### 2.2.1 ISupplierRepository

**ไฟล์**: `ISupplierRepository.cs`

```csharp
using PCF.Domain.Entities.Master;

namespace PCF.Domain.Repositories;

/// <summary>
/// Repository interface for Supplier entity
/// </summary>
public interface ISupplierRepository
{
    /// <summary>
    /// Get supplier by ID
    /// </summary>
    Task<Supplier?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get supplier by code
    /// </summary>
    Task<Supplier?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all active suppliers
    /// </summary>
    Task<IEnumerable<Supplier>> GetActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get suppliers with pagination
    /// </summary>
    Task<(IEnumerable<Supplier> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm = null,
        bool? activeOnly = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get supplier with all related products
    /// </summary>
    Task<Supplier?> GetWithProductsAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if supplier code already exists
    /// </summary>
    Task<bool> ExistsByCodeAsync(string code, string? excludeId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get suppliers by rating range
    /// </summary>
    Task<IEnumerable<Supplier>> GetByRatingRangeAsync(
        decimal minRating,
        decimal maxRating,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Search suppliers by name or code
    /// </summary>
    Task<IEnumerable<Supplier>> SearchAsync(
        string searchTerm,
        bool activeOnly = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Add new supplier
    /// </summary>
    Task<Supplier> AddAsync(Supplier supplier, CancellationToken cancellationToken = default);

    /// <summary>
    /// Update existing supplier
    /// </summary>
    Task UpdateAsync(Supplier supplier, CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft delete supplier (set active = false)
    /// </summary>
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Save changes to database
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

#### 2.2.2 ISupplierProductRepository

**ไฟล์**: `ISupplierProductRepository.cs`

```csharp
using PCF.Domain.Entities.Master;

namespace PCF.Domain.Repositories;

/// <summary>
/// Repository interface for SupplierProduct entity
/// </summary>
public interface ISupplierProductRepository
{
    Task<SupplierProduct?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IEnumerable<SupplierProduct>> GetBySupplierIdAsync(
        string supplierId,
        bool activeOnly = true,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<SupplierProduct>> GetByProductIdAsync(
        string productId,
        bool activeOnly = true,
        CancellationToken cancellationToken = default);

    Task<(IEnumerable<SupplierProduct> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? supplierId = null,
        string? productId = null,
        bool? activeOnly = true,
        CancellationToken cancellationToken = default);

    Task<SupplierProduct?> GetPreferredSupplierForProductAsync(
        string productId,
        DateTime? effectiveDate = null,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<SupplierProduct>> GetPreferredSuppliersAsync(
        bool activeOnly = true,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<SupplierProduct>> GetByEffectiveDateAsync(
        DateTime effectiveDate,
        string? supplierId = null,
        string? productId = null,
        CancellationToken cancellationToken = default);

    Task<SupplierProduct?> GetCheapestSupplierForProductAsync(
        string productId,
        DateTime? effectiveDate = null,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        string supplierId,
        string productId,
        string uomId,
        DateTime effectiveFrom,
        string? excludeId = null,
        CancellationToken cancellationToken = default);

    Task<SupplierProduct?> GetWithDetailsAsync(string id,
        CancellationToken cancellationToken = default);

    Task<SupplierProduct> AddAsync(SupplierProduct supplierProduct,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(SupplierProduct supplierProduct,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(string id, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

---

## Phase 3: Infrastructure Layer

### 3.1 สร้าง Repository Implementations

**โฟลเดอร์**: `/backend/PCF.Infrastructure/Repositories/`

#### 3.1.1 SupplierRepository

**ไฟล์**: `SupplierRepository.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using PCF.Domain.Entities.Master;
using PCF.Domain.Repositories;
using PCF.Infrastructure.Data;

namespace PCF.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for Supplier entity
/// </summary>
public class SupplierRepository : ISupplierRepository
{
    private readonly ProcureFreshDbContext _context;

    public SupplierRepository(ProcureFreshDbContext context)
    {
        _context = context;
    }

    public async Task<Supplier?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        return await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == id && s.Active, cancellationToken);
    }

    public async Task<Supplier?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Code == code && s.Active, cancellationToken);
    }

    public async Task<IEnumerable<Supplier>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Suppliers
            .Where(s => s.Active)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IEnumerable<Supplier> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm = null,
        bool? activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Suppliers.AsQueryable();

        if (activeOnly == true)
        {
            query = query.Where(s => s.Active);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim().ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(search) ||
                s.Code.ToLower().Contains(search) ||
                (s.ContactPerson != null && s.ContactPerson.ToLower().Contains(search)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(s => s.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<Supplier?> GetWithProductsAsync(string id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Suppliers
            .Include(s => s.SupplierProducts)
                .ThenInclude(sp => sp.Product)
            .Include(s => s.SupplierProducts)
                .ThenInclude(sp => sp.Uom)
            .FirstOrDefaultAsync(s => s.Id == id && s.Active, cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(string code, string? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Suppliers.Where(s => s.Code == code);

        if (!string.IsNullOrWhiteSpace(excludeId))
        {
            query = query.Where(s => s.Id != excludeId);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<IEnumerable<Supplier>> GetByRatingRangeAsync(
        decimal minRating,
        decimal maxRating,
        CancellationToken cancellationToken = default)
    {
        return await _context.Suppliers
            .Where(s => s.Active && s.Rating != null &&
                       s.Rating >= minRating && s.Rating <= maxRating)
            .OrderByDescending(s => s.Rating)
            .ThenBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Supplier>> SearchAsync(
        string searchTerm,
        bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Suppliers.AsQueryable();

        if (activeOnly)
        {
            query = query.Where(s => s.Active);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim().ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(search) ||
                s.Code.ToLower().Contains(search) ||
                (s.ContactPerson != null && s.ContactPerson.ToLower().Contains(search)) ||
                (s.ContactEmail != null && s.ContactEmail.ToLower().Contains(search)));
        }

        return await query
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Supplier> AddAsync(Supplier supplier,
        CancellationToken cancellationToken = default)
    {
        await _context.Suppliers.AddAsync(supplier, cancellationToken);
        return supplier;
    }

    public async Task UpdateAsync(Supplier supplier,
        CancellationToken cancellationToken = default)
    {
        _context.Suppliers.Update(supplier);
        await Task.CompletedTask;
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var supplier = await _context.Suppliers.FindAsync(new object[] { id }, cancellationToken);
        if (supplier != null)
        {
            supplier.Active = false;
            _context.Suppliers.Update(supplier);
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
```

#### 3.1.2 SupplierProductRepository

**ไฟล์**: `SupplierProductRepository.cs` - ใช้แบบเดียวกับ SupplierRepository แต่เปลี่ยนเป็น SupplierProduct

### 3.2 อัปเดต DbContext

**ไฟล์**: `/backend/PCF.Infrastructure/Data/ProcureFreshDbContext.cs`

```csharp
// เพิ่ม using
using PCF.Domain.Entities.Master;

// เพิ่ม DbSets
public DbSet<Supplier> Suppliers { get; set; }
public DbSet<SupplierProduct> SupplierProducts { get; set; }

// ใน OnModelCreating() เพิ่ม configuration

// ใน ConfigureValueGeneration() method
modelBuilder.Entity<Supplier>()
    .Property(s => s.Id)
    .HasColumnType("character varying")
    .HasColumnName("id")
    .ValueGeneratedOnAdd()
    .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

modelBuilder.Entity<SupplierProduct>()
    .Property(sp => sp.Id)
    .HasColumnType("character varying")
    .HasColumnName("id")
    .ValueGeneratedOnAdd()
    .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);

// ใน ConfigureRelationships() method
modelBuilder.Entity<SupplierProduct>()
    .HasOne(sp => sp.Supplier)
    .WithMany(s => s.SupplierProducts)
    .HasForeignKey(sp => sp.SupplierId)
    .OnDelete(DeleteBehavior.Cascade);

// ใน ConfigureIndexes() method
// Supplier indexes
modelBuilder.Entity<Supplier>()
    .HasIndex(s => s.Code)
    .IsUnique();

modelBuilder.Entity<Supplier>()
    .HasIndex(s => s.Active);

modelBuilder.Entity<Supplier>()
    .HasIndex(s => s.Rating);

// SupplierProduct indexes
modelBuilder.Entity<SupplierProduct>()
    .HasIndex(sp => sp.SupplierId);

modelBuilder.Entity<SupplierProduct>()
    .HasIndex(sp => sp.ProductId);

modelBuilder.Entity<SupplierProduct>()
    .HasIndex(sp => new { sp.SupplierId, sp.ProductId, sp.UomId, sp.EffectiveFrom })
    .IsUnique();
```

---

## Phase 4: Application Layer (CQRS)

### 4.1 สร้าง DTOs

**โฟลเดอร์**: `/backend/PCF.Application/Master/Suppliers/DTOs/`

#### 4.1.1 SupplierDto

**ไฟล์**: `SupplierDto.cs`

```csharp
namespace PCF.Application.Master.Suppliers.DTOs;

/// <summary>
/// DTO for Supplier entity
/// </summary>
public class SupplierDto
{
    public string Id { get; set; } = null!;
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? ContactPerson { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Address { get; set; }
    public string? TaxId { get; set; }
    public string? PaymentTerms { get; set; }
    public string Currency { get; set; } = "THB";
    public string? Notes { get; set; }
    public decimal? Rating { get; set; }
    public bool Active { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
}
```

#### 4.1.2 CreateSupplierDto

**ไฟล์**: `CreateSupplierDto.cs`

```csharp
using System.ComponentModel.DataAnnotations;

namespace PCF.Application.Master.Suppliers.DTOs;

/// <summary>
/// DTO for creating a new Supplier
/// </summary>
public class CreateSupplierDto
{
    [Required(ErrorMessage = "Supplier code is required")]
    [MaxLength(64)]
    public string Code { get; set; } = null!;

    [Required(ErrorMessage = "Supplier name is required")]
    [MaxLength(256)]
    public string Name { get; set; } = null!;

    [MaxLength(256)]
    public string? ContactPerson { get; set; }

    [MaxLength(64)]
    public string? ContactPhone { get; set; }

    [MaxLength(256)]
    [EmailAddress]
    public string? ContactEmail { get; set; }

    public string? Address { get; set; }

    [MaxLength(64)]
    public string? TaxId { get; set; }

    [MaxLength(64)]
    public string? PaymentTerms { get; set; }

    [MaxLength(8)]
    public string Currency { get; set; } = "THB";

    public string? Notes { get; set; }

    [Range(0.0, 5.0, ErrorMessage = "Rating must be between 0.00 and 5.00")]
    public decimal? Rating { get; set; }

    public bool Active { get; set; } = true;
}
```

#### 4.1.3 UpdateSupplierDto, SupplierProductDto, CreateSupplierProductDto

สร้างแบบเดียวกัน

### 4.2 สร้าง Commands

**โฟลเดอร์**: `/backend/PCF.Application/Master/Suppliers/Commands/`

#### 4.2.1 CreateSupplierCommand

**ไฟล์**: `CreateSupplierCommand.cs`

```csharp
using PCF.Application.Master.Suppliers.DTOs;

namespace PCF.Application.Master.Suppliers.Commands;

/// <summary>
/// Command to create a new Supplier
/// </summary>
public class CreateSupplierCommand
{
    public CreateSupplierDto Supplier { get; set; } = null!;
    public string CreatedBy { get; set; } = null!;
}

/// <summary>
/// Result for CreateSupplierCommand
/// </summary>
public class CreateSupplierCommandResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public SupplierDto? Supplier { get; set; }
}
```

#### 4.2.2 Commands อื่นๆ

- UpdateSupplierCommand
- DeleteSupplierCommand
- CreateSupplierProductCommand
- UpdateSupplierProductCommand
- DeleteSupplierProductCommand

### 4.3 สร้าง Queries

**โฟลเดอร์**: `/backend/PCF.Application/Master/Suppliers/Queries/`

#### 4.3.1 GetSupplierByIdQuery

**ไฟล์**: `GetSupplierByIdQuery.cs`

```csharp
using PCF.Application.Master.Suppliers.DTOs;

namespace PCF.Application.Master.Suppliers.Queries;

/// <summary>
/// Query to get a Supplier by ID
/// </summary>
public class GetSupplierByIdQuery
{
    public string SupplierId { get; set; } = null!;
    public bool IncludeProducts { get; set; } = false;
}

/// <summary>
/// Result for GetSupplierByIdQuery
/// </summary>
public class GetSupplierByIdQueryResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public SupplierDto? Supplier { get; set; }
    public IEnumerable<SupplierProductDto>? Products { get; set; }
}
```

#### 4.3.2 Queries อื่นๆ

- GetAllSuppliersQuery
- GetSupplierPagedQuery
- GetSupplierProductsBySupplierIdQuery
- GetSupplierProductsByProductIdQuery
- GetPreferredSupplierForProductQuery

### 4.4 สร้าง Handlers

**โฟลเดอร์**: `/backend/PCF.Application/Master/Suppliers/Handlers/`

#### 4.4.1 CreateSupplierCommandHandler

**ไฟล์**: `CreateSupplierCommandHandler.cs`

```csharp
using PCF.Application.Master.Suppliers.Commands;
using PCF.Application.Master.Suppliers.DTOs;
using PCF.Domain.Entities.Master;
using PCF.Domain.Repositories;

namespace PCF.Application.Master.Suppliers.Handlers;

/// <summary>
/// Handler for CreateSupplierCommand
/// </summary>
public class CreateSupplierCommandHandler
{
    private readonly ISupplierRepository _supplierRepository;

    public CreateSupplierCommandHandler(ISupplierRepository supplierRepository)
    {
        _supplierRepository = supplierRepository;
    }

    public async Task<CreateSupplierCommandResult> HandleAsync(CreateSupplierCommand command)
    {
        // Check if code already exists
        var codeExists = await _supplierRepository.ExistsByCodeAsync(command.Supplier.Code);
        if (codeExists)
        {
            return new CreateSupplierCommandResult
            {
                Success = false,
                Message = $"Supplier with code '{command.Supplier.Code}' already exists"
            };
        }

        // Create new supplier entity
        var supplier = new Supplier
        {
            Code = command.Supplier.Code,
            Name = command.Supplier.Name,
            ContactPerson = command.Supplier.ContactPerson,
            ContactPhone = command.Supplier.ContactPhone,
            ContactEmail = command.Supplier.ContactEmail,
            Address = command.Supplier.Address,
            TaxId = command.Supplier.TaxId,
            PaymentTerms = command.Supplier.PaymentTerms,
            Currency = command.Supplier.Currency,
            Notes = command.Supplier.Notes,
            Rating = command.Supplier.Rating,
            Active = command.Supplier.Active,
            CreatedBy = command.CreatedBy,
            UpdatedBy = command.CreatedBy
        };

        // Add to repository
        await _supplierRepository.AddAsync(supplier);
        await _supplierRepository.SaveChangesAsync();

        return new CreateSupplierCommandResult
        {
            Success = true,
            Message = "Supplier created successfully",
            Supplier = new SupplierDto
            {
                Id = supplier.Id,
                Code = supplier.Code,
                Name = supplier.Name,
                ContactPerson = supplier.ContactPerson,
                ContactPhone = supplier.ContactPhone,
                ContactEmail = supplier.ContactEmail,
                Address = supplier.Address,
                TaxId = supplier.TaxId,
                PaymentTerms = supplier.PaymentTerms,
                Currency = supplier.Currency,
                Notes = supplier.Notes,
                Rating = supplier.Rating,
                Active = supplier.Active,
                CreatedAt = supplier.CreatedAt,
                UpdatedAt = supplier.UpdatedAt,
                CreatedBy = supplier.CreatedBy,
                UpdatedBy = supplier.UpdatedBy
            }
        };
    }
}
```

#### 4.4.2 Handlers อื่นๆ

- UpdateSupplierCommandHandler
- DeleteSupplierCommandHandler
- CreateSupplierProductCommandHandler
- GetSupplierByIdQueryHandler
- GetSupplierPagedQueryHandler
- GetSupplierProductsBySupplierIdQueryHandler

---

## Phase 5: API Layer

### 5.1 สร้าง API Endpoints

**โฟลเดอร์**: `/backend/PCF.API/Endpoints/Master/`

**ไฟล์**: `SupplierEndpoints.cs`

```csharp
using Microsoft.AspNetCore.Mvc;
using PCF.Application.Master.Suppliers.Commands;
using PCF.Application.Master.Suppliers.Queries;
using PCF.Application.Master.Suppliers.Handlers;

namespace PCF.API.Endpoints.Master;

public static class SupplierEndpoints
{
    public static void MapSupplierEndpoints(this WebApplication app)
    {
        var suppliers = app.MapGroup("/api/suppliers")
            .WithTags("Suppliers")
            .WithOpenApi();

        // GET /api/suppliers/{id}
        suppliers.MapGet("/{id}", async (
            string id,
            [FromQuery] bool includeProducts,
            [FromServices] GetSupplierByIdQueryHandler handler) =>
        {
            var query = new GetSupplierByIdQuery
            {
                SupplierId = id,
                IncludeProducts = includeProducts
            };

            var result = await handler.HandleAsync(query);

            if (!result.Success)
            {
                return Results.NotFound(result);
            }

            return Results.Ok(result);
        })
        .WithName("GetSupplierById")
        .WithSummary("Get supplier by ID")
        .WithDescription("Retrieve a supplier by its ID, optionally include products");

        // GET /api/suppliers/paged
        suppliers.MapGet("/paged", async (
            [FromQuery] int pageNumber,
            [FromQuery] int pageSize,
            [FromQuery] string? searchTerm,
            [FromQuery] bool? activeOnly,
            [FromServices] GetSupplierPagedQueryHandler handler) =>
        {
            var query = new GetSupplierPagedQuery
            {
                PageNumber = pageNumber > 0 ? pageNumber : 1,
                PageSize = pageSize > 0 ? pageSize : 10,
                SearchTerm = searchTerm,
                ActiveOnly = activeOnly
            };

            var result = await handler.HandleAsync(query);

            return Results.Ok(result);
        })
        .WithName("GetSuppliersPaged")
        .WithSummary("Get suppliers with pagination")
        .WithDescription("Retrieve suppliers with pagination and optional search");

        // POST /api/suppliers
        suppliers.MapPost("/", async (
            HttpContext httpContext,
            [FromBody] CreateSupplierCommand command,
            [FromServices] CreateSupplierCommandHandler handler) =>
        {
            // Get user ID from claims (assuming JWT auth)
            var userId = httpContext.User.FindFirst("sub")?.Value ?? "SYSTEM";
            command.CreatedBy = userId;

            var result = await handler.HandleAsync(command);

            if (!result.Success)
            {
                return Results.BadRequest(result);
            }

            return Results.Created($"/api/suppliers/{result.Supplier?.Id}", result);
        })
        .WithName("CreateSupplier")
        .WithSummary("Create a new supplier")
        .WithDescription("Create a new supplier record");

        // PUT /api/suppliers/{id}
        suppliers.MapPut("/{id}", async (
            string id,
            HttpContext httpContext,
            [FromBody] UpdateSupplierCommand command,
            [FromServices] UpdateSupplierCommandHandler handler) =>
        {
            if (command.Supplier.Id != id)
            {
                return Results.BadRequest(new { Success = false, Message = "ID mismatch" });
            }

            var userId = httpContext.User.FindFirst("sub")?.Value ?? "SYSTEM";
            command.UpdatedBy = userId;

            var result = await handler.HandleAsync(command);

            if (!result.Success)
            {
                return Results.BadRequest(result);
            }

            return Results.Ok(result);
        })
        .WithName("UpdateSupplier")
        .WithSummary("Update an existing supplier")
        .WithDescription("Update supplier information");

        // DELETE /api/suppliers/{id}
        suppliers.MapDelete("/{id}", async (
            string id,
            HttpContext httpContext,
            [FromServices] DeleteSupplierCommandHandler handler) =>
        {
            var userId = httpContext.User.FindFirst("sub")?.Value ?? "SYSTEM";

            var command = new DeleteSupplierCommand
            {
                SupplierId = id,
                DeletedBy = userId
            };

            var result = await handler.HandleAsync(command);

            if (!result.Success)
            {
                return Results.NotFound(result);
            }

            return Results.Ok(result);
        })
        .WithName("DeleteSupplier")
        .WithSummary("Delete a supplier")
        .WithDescription("Soft delete a supplier (sets active = false)");

        // เพิ่ม endpoints อื่นๆ สำหรับ supplier products
    }
}
```

### 5.2 ลงทะเบียน Services ใน DI Container

**ไฟล์**: `/backend/PCF.API/Program.cs`

```csharp
// เพิ่ม using statements
using PCF.API.Endpoints.Master;
using PCF.Application.Master.Suppliers.Handlers;
using PCF.Domain.Repositories;
using PCF.Infrastructure.Repositories;

// ลงทะเบียน Repositories
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<ISupplierProductRepository, SupplierProductRepository>();

// ลงทะเบียน Handlers
builder.Services.AddScoped<CreateSupplierCommandHandler>();
builder.Services.AddScoped<UpdateSupplierCommandHandler>();
builder.Services.AddScoped<DeleteSupplierCommandHandler>();
builder.Services.AddScoped<CreateSupplierProductCommandHandler>();
builder.Services.AddScoped<GetSupplierByIdQueryHandler>();
builder.Services.AddScoped<GetSupplierPagedQueryHandler>();
builder.Services.AddScoped<GetSupplierProductsBySupplierIdQueryHandler>();

// Map endpoints
app.MapSupplierEndpoints();
```

### 5.3 Build และ Test

```bash
cd /Users/notactics/Project/pcf/backend
dotnet build PCF.sln
```

**ตรวจสอบ:**
- ✅ Build สำเร็จ (0 errors)
- ✅ Warnings ที่ยอมรับได้

---

## Phase 6: Frontend Layer

### 6.1 สร้าง TypeScript Types

**โฟลเดอร์**: `/frontend/apps/bo/src/types/`

**ไฟล์**: `supplier.ts`

```typescript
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

// เพิ่ม interfaces อื่นๆ
```

### 6.2 สร้าง API Client

**โฟลเดอร์**: `/frontend/apps/bo/src/lib/`

#### 6.2.1 Base API Client

**ไฟล์**: `api-client.ts`

```typescript
/**
 * Base API client configuration
 */

const API_BASE_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5101';

export class ApiError extends Error {
  constructor(
    message: string,
    public status: number,
    public data?: any
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

export async function apiRequest<T>(
  endpoint: string,
  options?: RequestInit
): Promise<T> {
  const url = `${API_BASE_URL}${endpoint}`;

  const response = await fetch(url, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      ...options?.headers,
    },
  });

  if (!response.ok) {
    const errorData = await response.json().catch(() => null);
    throw new ApiError(
      errorData?.message || `HTTP error! status: ${response.status}`,
      response.status,
      errorData
    );
  }

  return response.json();
}
```

#### 6.2.2 Supplier API Client

**ไฟล์**: `supplier-api.ts`

```typescript
/**
 * API client for Supplier operations
 */

import { apiRequest } from './api-client';
import type {
  Supplier,
  CreateSupplierDto,
  UpdateSupplierDto,
  SupplierPagedResponse,
  SupplierResponse,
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
   * Delete supplier
   */
  delete: async (id: string): Promise<{ success: boolean; message?: string }> => {
    return apiRequest<{ success: boolean; message?: string }>(
      `/api/suppliers/${id}`,
      {
        method: 'DELETE',
      }
    );
  },
};
```

### 6.3 สร้าง Pages

**โฟลเดอร์**: `/frontend/apps/bo/src/app/suppliers/`

#### 6.3.1 Supplier List Page

**ไฟล์**: `page.tsx`

```typescript
'use client';

import { useState, useEffect } from 'react';
import Link from 'next/link';
import { supplierApi } from '@/lib/supplier-api';
import type { Supplier } from '@/types/supplier';

export default function SuppliersPage() {
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [searchTerm, setSearchTerm] = useState('');
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(10);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);

  useEffect(() => {
    fetchSuppliers();
  }, [pageNumber, searchTerm]);

  const fetchSuppliers = async () => {
    try {
      setLoading(true);
      setError(null);
      const response = await supplierApi.getPaged({
        pageNumber,
        pageSize,
        searchTerm: searchTerm || undefined,
        activeOnly: true,
      });

      if (response.success && response.suppliers) {
        setSuppliers(response.suppliers);
        setTotalCount(response.totalCount);
        setTotalPages(response.totalPages);
      } else {
        setError(response.message || 'Failed to fetch suppliers');
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
    } finally {
      setLoading(false);
    }
  };

  const handleDelete = async (id: string, name: string) => {
    if (!confirm(`Are you sure you want to delete supplier "${name}"?`)) {
      return;
    }

    try {
      const response = await supplierApi.delete(id);
      if (response.success) {
        alert('Supplier deleted successfully');
        fetchSuppliers();
      } else {
        alert(response.message || 'Failed to delete supplier');
      }
    } catch (err) {
      alert(err instanceof Error ? err.message : 'An error occurred');
    }
  };

  return (
    <div className="min-h-screen p-8">
      <div className="max-w-7xl mx-auto">
        {/* Header */}
        <div className="flex justify-between items-center mb-6">
          <h1 className="text-3xl font-bold">Suppliers</h1>
          <Link
            href="/suppliers/new"
            className="bg-blue-600 text-white px-4 py-2 rounded hover:bg-blue-700"
          >
            + New Supplier
          </Link>
        </div>

        {/* Search */}
        <form onSubmit={(e) => { e.preventDefault(); setPageNumber(1); fetchSuppliers(); }} className="mb-6">
          <div className="flex gap-2">
            <input
              type="text"
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              placeholder="Search suppliers..."
              className="flex-1 px-4 py-2 border rounded"
            />
            <button
              type="submit"
              className="bg-gray-600 text-white px-6 py-2 rounded hover:bg-gray-700"
            >
              Search
            </button>
          </div>
        </form>

        {/* Error */}
        {error && (
          <div className="bg-red-100 border border-red-400 text-red-700 px-4 py-3 rounded mb-4">
            {error}
          </div>
        )}

        {/* Loading */}
        {loading && (
          <div className="text-center py-8">
            <p className="text-gray-600">Loading suppliers...</p>
          </div>
        )}

        {/* Table */}
        {!loading && !error && (
          <>
            <div className="bg-white shadow rounded-lg overflow-hidden">
              <table className="min-w-full divide-y divide-gray-200">
                <thead className="bg-gray-50">
                  <tr>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Code
                    </th>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Name
                    </th>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Contact Person
                    </th>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Email
                    </th>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Rating
                    </th>
                    <th className="px-6 py-3 text-right text-xs font-medium text-gray-500 uppercase">
                      Actions
                    </th>
                  </tr>
                </thead>
                <tbody className="bg-white divide-y divide-gray-200">
                  {suppliers.length === 0 ? (
                    <tr>
                      <td colSpan={6} className="px-6 py-4 text-center text-gray-500">
                        No suppliers found
                      </td>
                    </tr>
                  ) : (
                    suppliers.map((supplier) => (
                      <tr key={supplier.id} className="hover:bg-gray-50">
                        <td className="px-6 py-4 whitespace-nowrap text-sm font-medium">
                          {supplier.code}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-sm">
                          {supplier.name}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-sm">
                          {supplier.contactPerson || '-'}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-sm">
                          {supplier.contactEmail || '-'}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-sm">
                          {supplier.rating ? `${supplier.rating.toFixed(2)} / 5.00` : '-'}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-right text-sm font-medium">
                          <Link
                            href={`/suppliers/${supplier.id}`}
                            className="text-blue-600 hover:text-blue-900 mr-4"
                          >
                            View
                          </Link>
                          <Link
                            href={`/suppliers/${supplier.id}/edit`}
                            className="text-green-600 hover:text-green-900 mr-4"
                          >
                            Edit
                          </Link>
                          <button
                            onClick={() => handleDelete(supplier.id, supplier.name)}
                            className="text-red-600 hover:text-red-900"
                          >
                            Delete
                          </button>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>

            {/* Pagination */}
            {totalPages > 1 && (
              <div className="mt-4 flex items-center justify-between">
                <p className="text-sm text-gray-700">
                  Showing page {pageNumber} of {totalPages} (Total: {totalCount} suppliers)
                </p>
                <div className="flex gap-2">
                  <button
                    onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
                    disabled={pageNumber === 1}
                    className="px-4 py-2 border rounded disabled:opacity-50"
                  >
                    Previous
                  </button>
                  <button
                    onClick={() => setPageNumber((p) => Math.min(totalPages, p + 1))}
                    disabled={pageNumber === totalPages}
                    className="px-4 py-2 border rounded disabled:opacity-50"
                  >
                    Next
                  </button>
                </div>
              </div>
            )}
          </>
        )}
      </div>
    </div>
  );
}
```

#### 6.3.2 Create Supplier Page

**ไฟล์**: `new/page.tsx` - ใช้แบบเดียวกันกับตัวอย่างข้างต้น

#### 6.3.3 Supplier Detail Page

**ไฟล์**: `[id]/page.tsx` - ใช้แบบเดียวกันกับตัวอย่างข้างต้น

---

## Testing & Verification

### ทดสอบ Backend

```bash
# Build
cd backend
dotnet build PCF.sln

# Run API
cd PCF.API
dotnet run dev
```

**ทดสอบ Endpoints:**

```bash
# Get suppliers (paginated)
curl http://localhost:5101/api/suppliers/paged?pageNumber=1&pageSize=10

# Create supplier
curl -X POST http://localhost:5101/api/suppliers \
  -H "Content-Type: application/json" \
  -d '{
    "supplier": {
      "code": "TEST001",
      "name": "Test Supplier",
      "currency": "THB",
      "active": true
    }
  }'

# Get supplier by ID
curl http://localhost:5101/api/suppliers/SUP-000001?includeProducts=true
```

### ทดสอบ Frontend

```bash
# Install dependencies
cd frontend/apps/bo
pnpm install

# Run dev server
pnpm dev
```

**เปิด browser:**
- http://localhost:3000/suppliers
- ทดสอบ CRUD operations
- ทดสอบ search และ pagination

---

## Troubleshooting

### ปัญหาที่พบบ่อย

#### 1. Duplicate Column Attribute

**Error**: `error CS0579: Duplicate 'Column' attribute`

**สาเหตุ**: ใช้ Column attribute 2 ครั้งในคอลัมน์เดียวกัน

**วิธีแก้**:
```csharp
// ❌ ผิด
[Column("unit_price")]
[Column(TypeName = "numeric(18,4)")]
public decimal? UnitPrice { get; set; }

// ✅ ถูก
[Column("unit_price", TypeName = "numeric(18,4)")]
public decimal? UnitPrice { get; set; }
```

#### 2. Foreign Key Constraint Violation

**Error**: `violates foreign key constraint`

**สาเหตุ**: ใช้ `= string.Empty` แทน `= null!` ใน entity property

**วิธีแก้**:
```csharp
// ❌ ผิด
public string SupplierId { get; set; } = string.Empty;

// ✅ ถูก
public string SupplierId { get; set; } = null!;
```

#### 3. CORS Error ใน Frontend

**Error**: `Access to fetch at ... has been blocked by CORS policy`

**วิธีแก้**: เช็ค CORS configuration ใน Program.cs

```csharp
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

app.UseCors();
```

#### 4. Build Error - Missing Reference

**Error**: `The type or namespace name 'XXX' could not be found`

**วิธีแก้**: เช็ค using statements และ project references

```bash
# เช็ค project references
dotnet list PCF.API/PCF.API.csproj reference
dotnet list PCF.Application/PCF.Application.csproj reference
```

---

## สรุป

เอกสารนี้ครอบคลุมทุกขั้นตอนในการพัฒนา Feature ใหม่ตั้งแต่:

1. ✅ Database Schema Design และ Migration Scripts
2. ✅ Domain Entities และ Repository Interfaces
3. ✅ Repository Implementations และ EF Core Configuration
4. ✅ Application Layer (DTOs, Commands, Queries, Handlers)
5. ✅ API Endpoints และ Dependency Injection
6. ✅ Frontend (Types, API Client, Pages)
7. ✅ Testing และ Troubleshooting

**ใช้เป็น Template สำหรับ Feature อื่นๆ เช่น:**
- Customer Management
- Product Management
- Order Management
- Inventory Management
- Report Generation

---

**วันที่อัปเดตล่าสุด**: 2025-10-21

**ผู้เขียน**: Development Team

**สถานะ**: ✅ Complete และ Verified
