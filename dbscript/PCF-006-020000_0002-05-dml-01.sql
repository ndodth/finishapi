-- ============================================================================
-- Script: PCF-006-020000_0002-05-dml-01.sql
-- Description: Initial Data - System Roles and Default Role Permissions
-- Version: 006
-- Component: 020000_0002 (Authentication - Initial Data)
-- Type: DML (Data Manipulation Language)
-- Sequence: 01
-- Author: System
-- Date: 2025-10-21
-- ============================================================================
-- Dependencies: roles table, permissions table, role_permissions table
-- ============================================================================

BEGIN;

-- ============================================================================
-- Insert System Roles
-- ============================================================================
-- These are the core system roles required for application functionality
-- system_role = true means the role cannot be deleted through the UI

INSERT INTO roles (name, display_name, description, system_role, active)
VALUES
    ('SuperAdmin', 'Super Administrator', 'ผู้ดูแลระบบสูงสุด มีสิทธิ์เข้าถึงทุกฟังก์ชัน', true, true),
    ('Admin', 'Administrator', 'ผู้ดูแลระบบ มีสิทธิ์จัดการระบบส่วนใหญ่', true, true),
    ('Manager', 'Manager', 'ผู้จัดการ มีสิทธิ์จัดการข้อมูล Supplier และการจัดซื้อ', true, true),
    ('Purchaser', 'Purchaser', 'พนักงานจัดซื้อ มีสิทธิ์ดูข้อมูลและสร้าง Purchase Order', true, true),
    ('User', 'User', 'ผู้ใช้งานทั่วไป', false, true)
ON CONFLICT (name) DO UPDATE
SET display_name = EXCLUDED.display_name,
    description = EXCLUDED.description,
    system_role = EXCLUDED.system_role,
    active = EXCLUDED.active,
    updated_at = CURRENT_TIMESTAMP;

-- ============================================================================
-- Assign Permissions to Roles
-- ============================================================================
-- This section assigns supplier-related permissions to appropriate roles
-- Permissions must already exist in the permissions table

-- Function to assign permissions to role
CREATE OR REPLACE FUNCTION assign_permissions_to_role(
    p_role_name VARCHAR,
    p_resources TEXT[],
    p_actions TEXT[] DEFAULT NULL -- NULL means all actions for the resources
)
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

    -- Assign permissions
    FOR v_permission_id IN
        SELECT id FROM permissions
        WHERE resource = ANY(p_resources)
          AND (p_actions IS NULL OR action = ANY(p_actions))
    LOOP
        INSERT INTO role_permissions (role_id, permission_id)
        VALUES (v_role_id, v_permission_id)
        ON CONFLICT (role_id, permission_id) DO NOTHING;
    END LOOP;

    IF p_actions IS NULL THEN
        RAISE NOTICE 'Assigned all permissions for resources % to role: %', p_resources, p_role_name;
    ELSE
        RAISE NOTICE 'Assigned permissions (%) for resources % to role: %', p_actions, p_resources, p_role_name;
    END IF;
END;
$$ LANGUAGE plpgsql;

-- ============================================================================
-- SuperAdmin: Full access to all supplier-related resources
-- ============================================================================
SELECT assign_permissions_to_role(
    'SuperAdmin',
    ARRAY['suppliers', 'supplier_products']
);

-- ============================================================================
-- Admin: Full access to all supplier-related resources
-- ============================================================================
SELECT assign_permissions_to_role(
    'Admin',
    ARRAY['suppliers', 'supplier_products']
);

-- ============================================================================
-- Manager: Full access to all supplier-related resources
-- ============================================================================
SELECT assign_permissions_to_role(
    'Manager',
    ARRAY['suppliers', 'supplier_products']
);

-- ============================================================================
-- Purchaser: Read-only access to supplier-related resources
-- ============================================================================
SELECT assign_permissions_to_role(
    'Purchaser',
    ARRAY['suppliers', 'supplier_products'],
    ARRAY['read']
);

-- ============================================================================
-- Display assigned permissions
-- ============================================================================
DO $$
DECLARE
    v_count INTEGER;
BEGIN
    SELECT COUNT(*) INTO v_count
    FROM role_permissions rp
    JOIN roles r ON rp.role_id = r.id
    JOIN permissions p ON rp.permission_id = p.id
    WHERE p.resource IN ('suppliers', 'supplier_products');

    RAISE NOTICE '---';
    RAISE NOTICE 'Total supplier-related role permissions assigned: %', v_count;
    RAISE NOTICE '---';
END $$;

-- ============================================================================
-- Clean up temporary function
-- ============================================================================
DROP FUNCTION IF EXISTS assign_permissions_to_role;

COMMIT;

-- ============================================================================
-- Verification Query (commented out - uncomment to verify)
-- ============================================================================
/*
SELECT
    r.name AS role_name,
    r.display_name,
    p.resource,
    p.action,
    p.description
FROM role_permissions rp
JOIN roles r ON rp.role_id = r.id
JOIN permissions p ON rp.permission_id = p.id
WHERE p.resource IN ('suppliers', 'supplier_products')
ORDER BY r.name, p.resource, p.action;
*/
