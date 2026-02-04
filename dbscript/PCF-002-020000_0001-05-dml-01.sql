-- ============================================================================
-- Script: PCF-002-020000_0001-05-dml-01.sql
-- Description: Authentication & Authorization - Seed Data (Roles & Permissions)
-- Version: 002
-- Component: 020000_0001 (Authentication Module)
-- Type: DML (Data Manipulation Language)
-- Sequence: 01
-- ============================================================================

-- ============================================================================
-- Insert Default Roles
-- ============================================================================
INSERT INTO roles (name, display_name, description, system_role) VALUES
('SuperAdmin', 'Super Administrator', 'ผู้ดูแลระบบสูงสุด มีสิทธิ์ทุกอย่าง ไม่สามารถลบได้', true),
('Admin', 'Administrator', 'ผู้ดูแลระบบ มีสิทธิ์ส่วนใหญ่ในระบบ', false),
('Manager', 'Manager', 'ผู้จัดการ มีสิทธิ์อนุมัติและดูรายงาน', false),
('Purchaser', 'Purchaser', 'เจ้าหน้าที่จัดซื้อ จัดการ Purchase Order', false),
('Warehouse', 'Warehouse Staff', 'เจ้าหน้าที่คลัง จัดการสินค้าคงคลัง', false),
('Sales', 'Sales Staff', 'เจ้าหน้าที่ขาย จัดการ Sales Order', false),
('Viewer', 'Viewer', 'ผู้ดูข้อมูล สิทธิ์อ่านอย่างเดียว', false);

-- ============================================================================
-- Insert Permissions
-- ============================================================================

-- Product Permissions
INSERT INTO permissions (resource, action, description) VALUES
('Product', 'Create', 'สร้างสินค้าใหม่'),
('Product', 'Read', 'ดูข้อมูลสินค้า'),
('Product', 'Update', 'แก้ไขข้อมูลสินค้า'),
('Product', 'Delete', 'ลบสินค้า'),
('Product', 'Export', 'ส่งออกข้อมูลสินค้า'),
('Product', 'Import', 'นำเข้าข้อมูลสินค้า');

-- Customer Permissions
INSERT INTO permissions (resource, action, description) VALUES
('Customer', 'Create', 'สร้างลูกค้าใหม่'),
('Customer', 'Read', 'ดูข้อมูลลูกค้า'),
('Customer', 'Update', 'แก้ไขข้อมูลลูกค้า'),
('Customer', 'Delete', 'ลบลูกค้า'),
('Customer', 'Export', 'ส่งออกข้อมูลลูกค้า');

-- Supplier Permissions
INSERT INTO permissions (resource, action, description) VALUES
('Supplier', 'Create', 'สร้างผู้จัดจำหน่ายใหม่'),
('Supplier', 'Read', 'ดูข้อมูลผู้จัดจำหน่าย'),
('Supplier', 'Update', 'แก้ไขข้อมูลผู้จัดจำหน่าย'),
('Supplier', 'Delete', 'ลบผู้จัดจำหน่าย'),
('Supplier', 'Export', 'ส่งออกข้อมูลผู้จัดจำหน่าย');

-- Sales Order Permissions
INSERT INTO permissions (resource, action, description) VALUES
('SalesOrder', 'Create', 'สร้างใบสั่งขาย'),
('SalesOrder', 'Read', 'ดูใบสั่งขาย'),
('SalesOrder', 'Update', 'แก้ไขใบสั่งขาย'),
('SalesOrder', 'Delete', 'ลบใบสั่งขาย'),
('SalesOrder', 'Approve', 'อนุมัติใบสั่งขาย'),
('SalesOrder', 'Cancel', 'ยกเลิกใบสั่งขาย'),
('SalesOrder', 'Export', 'ส่งออกข้อมูลใบสั่งขาย');

-- Purchase Order Permissions
INSERT INTO permissions (resource, action, description) VALUES
('PurchaseOrder', 'Create', 'สร้างใบสั่งซื้อ'),
('PurchaseOrder', 'Read', 'ดูใบสั่งซื้อ'),
('PurchaseOrder', 'Update', 'แก้ไขใบสั่งซื้อ'),
('PurchaseOrder', 'Delete', 'ลบใบสั่งซื้อ'),
('PurchaseOrder', 'Approve', 'อนุมัติใบสั่งซื้อ'),
('PurchaseOrder', 'Cancel', 'ยกเลิกใบสั่งซื้อ'),
('PurchaseOrder', 'Export', 'ส่งออกข้อมูลใบสั่งซื้อ');

-- Warehouse Permissions
INSERT INTO permissions (resource, action, description) VALUES
('Warehouse', 'StockIn', 'รับสินค้าเข้าคลัง'),
('Warehouse', 'StockOut', 'จ่ายสินค้าออกจากคลัง'),
('Warehouse', 'StockAdjust', 'ปรับปรุงสต็อก'),
('Warehouse', 'StockTransfer', 'โอนย้ายสต็อกระหว่างคลัง'),
('Warehouse', 'ViewStock', 'ดูสินค้าคงคลัง'),
('Warehouse', 'Export', 'ส่งออกข้อมูลคลัง');

-- Report Permissions
INSERT INTO permissions (resource, action, description) VALUES
('Report', 'ViewSales', 'ดูรายงานยอดขาย'),
('Report', 'ViewPurchase', 'ดูรายงานยอดซื้อ'),
('Report', 'ViewInventory', 'ดูรายงานสินค้าคงคลัง'),
('Report', 'ViewFinancial', 'ดูรายงานการเงิน'),
('Report', 'Export', 'ส่งออกรายงาน');

-- User Management Permissions
INSERT INTO permissions (resource, action, description) VALUES
('User', 'Create', 'สร้างผู้ใช้งานใหม่'),
('User', 'Read', 'ดูข้อมูลผู้ใช้งาน'),
('User', 'Update', 'แก้ไขข้อมูลผู้ใช้งาน'),
('User', 'Delete', 'ลบผู้ใช้งาน'),
('User', 'AssignRole', 'กำหนด Role ให้ผู้ใช้งาน'),
('User', 'GrantPermission', 'ให้สิทธิ์พิเศษแก่ผู้ใช้งาน'),
('User', 'ResetPassword', 'รีเซ็ตรหัสผ่านผู้ใช้งาน');

-- Role Management Permissions
INSERT INTO permissions (resource, action, description) VALUES
('Role', 'Create', 'สร้าง Role ใหม่'),
('Role', 'Read', 'ดูข้อมูล Role'),
('Role', 'Update', 'แก้ไขข้อมูล Role'),
('Role', 'Delete', 'ลบ Role'),
('Role', 'AssignPermission', 'กำหนดสิทธิ์ให้ Role');

-- Audit Permissions
INSERT INTO permissions (resource, action, description) VALUES
('Audit', 'ViewLogs', 'ดู Audit Logs'),
('Audit', 'ViewLoginHistory', 'ดูประวัติการเข้าสู่ระบบ'),
('Audit', 'ViewSessions', 'ดู Active Sessions'),
('Audit', 'RevokeSession', 'ยกเลิก Session');

-- System Permissions
INSERT INTO permissions (resource, action, description) VALUES
('System', 'Configure', 'ตั้งค่าระบบ'),
('System', 'Backup', 'สำรองข้อมูล'),
('System', 'Restore', 'กู้คืนข้อมูล'),
('System', 'ViewHealth', 'ดูสถานะระบบ');

-- ============================================================================
-- Assign Permissions to Roles
-- ============================================================================

-- SuperAdmin: ทุกสิทธิ์
INSERT INTO role_permissions (role_id, permission_id)
SELECT
    (SELECT id FROM roles WHERE name = 'SuperAdmin'),
    id
FROM permissions;

-- Admin: สิทธิ์ส่วนใหญ่ (ยกเว้น System.Backup, System.Restore)
INSERT INTO role_permissions (role_id, permission_id)
SELECT
    (SELECT id FROM roles WHERE name = 'Admin'),
    p.id
FROM permissions p
WHERE NOT (p.resource = 'System' AND p.action IN ('Backup', 'Restore'));

-- Manager: อนุมัติ + ดูรายงาน + ดูข้อมูล
INSERT INTO role_permissions (role_id, permission_id)
SELECT
    (SELECT id FROM roles WHERE name = 'Manager'),
    p.id
FROM permissions p
WHERE p.action IN ('Read', 'Approve', 'Export')
   OR (p.resource = 'Report' AND p.action LIKE 'View%')
   OR (p.resource = 'Audit' AND p.action LIKE 'View%');

-- Purchaser: จัดการ Purchase Order + ดูสินค้า/ผู้จัดจำหน่าย
INSERT INTO role_permissions (role_id, permission_id)
SELECT
    (SELECT id FROM roles WHERE name = 'Purchaser'),
    p.id
FROM permissions p
WHERE (p.resource = 'PurchaseOrder' AND p.action IN ('Create', 'Read', 'Update', 'Delete', 'Export'))
   OR (p.resource = 'Product' AND p.action IN ('Read', 'Create', 'Update'))
   OR (p.resource = 'Supplier' AND p.action IN ('Read', 'Create', 'Update'))
   OR (p.resource = 'Warehouse' AND p.action = 'ViewStock')
   OR (p.resource = 'Report' AND p.action IN ('ViewPurchase', 'Export'));

-- Warehouse: จัดการคลังสินค้า
INSERT INTO role_permissions (role_id, permission_id)
SELECT
    (SELECT id FROM roles WHERE name = 'Warehouse'),
    p.id
FROM permissions p
WHERE (p.resource = 'Warehouse')
   OR (p.resource = 'Product' AND p.action = 'Read')
   OR (p.resource = 'Report' AND p.action IN ('ViewInventory', 'Export'));

-- Sales: จัดการ Sales Order
INSERT INTO role_permissions (role_id, permission_id)
SELECT
    (SELECT id FROM roles WHERE name = 'Sales'),
    p.id
FROM permissions p
WHERE (p.resource = 'SalesOrder' AND p.action IN ('Create', 'Read', 'Update', 'Delete', 'Export'))
   OR (p.resource = 'Customer' AND p.action IN ('Read', 'Create', 'Update'))
   OR (p.resource = 'Product' AND p.action = 'Read')
   OR (p.resource = 'Warehouse' AND p.action = 'ViewStock')
   OR (p.resource = 'Report' AND p.action IN ('ViewSales', 'Export'));

-- Viewer: อ่านอย่างเดียว
INSERT INTO role_permissions (role_id, permission_id)
SELECT
    (SELECT id FROM roles WHERE name = 'Viewer'),
    p.id
FROM permissions p
WHERE p.action = 'Read'
   OR (p.resource = 'Report' AND p.action LIKE 'View%')
   OR (p.resource = 'Warehouse' AND p.action = 'ViewStock');

-- ============================================================================
-- Verification Queries
-- ============================================================================

-- Count roles
-- SELECT COUNT(*) AS role_count FROM roles;
-- Expected: 7 roles

-- Count permissions
-- SELECT COUNT(*) AS permission_count FROM permissions;
-- Expected: 65+ permissions

-- Count role_permissions
-- SELECT r.name, COUNT(rp.permission_id) AS permission_count
-- FROM roles r
-- LEFT JOIN role_permissions rp ON r.id = rp.role_id
-- GROUP BY r.id, r.name
-- ORDER BY r.name;
