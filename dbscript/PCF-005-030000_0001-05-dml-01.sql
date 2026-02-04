-- PCF-005-030000_0001-05-dml-01.sql
-- Description: Insert permissions and key configuration for supplier management
-- Author: System
-- Date: 2025-10-20
-- Dependencies: permissions, roles, role_permissions, key_config tables

BEGIN;

-- ============================================================================
-- Key Configuration for supplier (Parent Table)
-- ============================================================================

INSERT INTO key_config (
    key_table,
    key_column,
    prefix,
    separator,
    run_size,
    reset_by,
    active
) VALUES (
    'supplier',
    'id',
    'SUP',
    '-',
    6,
    'none',
    true
)
ON CONFLICT (key_table) DO UPDATE
SET prefix = EXCLUDED.prefix,
    separator = EXCLUDED.separator,
    run_size = EXCLUDED.run_size,
    reset_by = EXCLUDED.reset_by,
    updated_at = CURRENT_TIMESTAMP;

-- ============================================================================
-- Key Configuration for supplier_products (Child Table using Parent-Child Key)
-- ============================================================================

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
    'supplier',
    'supplier_products',
    'id',
    'id',
    'supplier_id',
    4,
    '-',
    true
)
ON CONFLICT (parent_table, child_table) DO UPDATE
SET parent_key_column = EXCLUDED.parent_key_column,
    child_key_column = EXCLUDED.child_key_column,
    child_parent_key_column = EXCLUDED.child_parent_key_column,
    runno_size = EXCLUDED.runno_size,
    separator = EXCLUDED.separator,
    updated_at = CURRENT_TIMESTAMP;

-- ============================================================================
-- Permissions for Supplier Management
-- ============================================================================

-- Supplier permissions
INSERT INTO permissions (resource, action, description) VALUES
('suppliers', 'create', 'สร้าง Supplier ใหม่'),
('suppliers', 'read', 'ดูข้อมูล Supplier'),
('suppliers', 'update', 'แก้ไขข้อมูล Supplier'),
('suppliers', 'delete', 'ลบ Supplier'),
('suppliers', 'manage', 'จัดการ Supplier ทั้งหมด')
ON CONFLICT (resource, action) DO UPDATE
SET description = EXCLUDED.description;

-- Supplier products permissions
INSERT INTO permissions (resource, action, description) VALUES
('supplier_products', 'create', 'เพิ่มสินค้าให้ Supplier'),
('supplier_products', 'read', 'ดูความสัมพันธ์ระหว่าง Supplier กับสินค้า'),
('supplier_products', 'update', 'แก้ไขความสัมพันธ์ระหว่าง Supplier กับสินค้า'),
('supplier_products', 'delete', 'ลบสินค้าออกจาก Supplier'),
('supplier_products', 'manage', 'จัดการความสัมพันธ์ระหว่าง Supplier กับสินค้าทั้งหมด'),
('supplier_products', 'set_preferred', 'กำหนด Supplier ที่ต้องการสำหรับสินค้า')
ON CONFLICT (resource, action) DO UPDATE
SET description = EXCLUDED.description;

-- ============================================================================
-- Assign Permissions to Roles
-- ============================================================================

-- Function to assign permissions to role
CREATE OR REPLACE FUNCTION assign_supplier_permissions_to_role(p_role_name VARCHAR)
RETURNS VOID AS $$
DECLARE
    v_role_id VARCHAR(64);
    v_permission_id VARCHAR(64);
BEGIN
    -- Get role ID
    SELECT id INTO v_role_id FROM roles WHERE name = p_role_name;

    IF v_role_id IS NULL THEN
        RAISE NOTICE 'Role % not found', p_role_name;
        RETURN;
    END IF;

    -- Assign supplier permissions
    FOR v_permission_id IN
        SELECT id FROM permissions
        WHERE resource IN ('suppliers', 'supplier_products')
    LOOP
        INSERT INTO role_permissions (role_id, permission_id)
        VALUES (v_role_id, v_permission_id)
        ON CONFLICT (role_id, permission_id) DO NOTHING;
    END LOOP;

    RAISE NOTICE 'Assigned supplier permissions to role: %', p_role_name;
END;
$$ LANGUAGE plpgsql;

-- Assign to SuperAdmin
SELECT assign_supplier_permissions_to_role('SuperAdmin');

-- Assign to Admin
SELECT assign_supplier_permissions_to_role('Admin');

-- Assign to Manager
SELECT assign_supplier_permissions_to_role('Manager');

-- Assign read-only to Purchaser
DO $$
DECLARE
    v_role_id VARCHAR(64);
    v_permission_id VARCHAR(64);
BEGIN
    SELECT id INTO v_role_id FROM roles WHERE name = 'Purchaser';

    IF v_role_id IS NOT NULL THEN
        -- Assign read permissions only
        FOR v_permission_id IN
            SELECT id FROM permissions
            WHERE resource IN ('suppliers', 'supplier_products')
              AND action = 'read'
        LOOP
            INSERT INTO role_permissions (role_id, permission_id)
            VALUES (v_role_id, v_permission_id)
            ON CONFLICT (role_id, permission_id) DO NOTHING;
        END LOOP;

        RAISE NOTICE 'Assigned read-only supplier permissions to Purchaser';
    END IF;
END;
$$;

-- Clean up temporary function
DROP FUNCTION IF EXISTS assign_supplier_permissions_to_role;

-- ============================================================================
-- Sample Data (Optional - for development/testing)
-- ============================================================================

-- Uncomment to insert sample suppliers
/*
INSERT INTO supplier (code, name, contact_person, contact_phone, contact_email, payment_terms, rating, active)
VALUES
('SUP001', 'ABC Supplies Co., Ltd.', 'John Doe', '02-123-4567', 'john@abc.com', 'NET30', 4.5, true),
('SUP002', 'XYZ Trading', 'Jane Smith', '02-987-6543', 'jane@xyz.com', 'COD', 4.0, true),
('SUP003', 'Fresh Produce Ltd.', 'Bob Wilson', '02-555-1234', 'bob@fresh.com', 'NET15', 4.8, true);
*/

COMMIT;
