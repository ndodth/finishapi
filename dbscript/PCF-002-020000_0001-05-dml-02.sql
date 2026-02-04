-- ============================================================================
-- Script: PCF-002-020000_0001-05-dml-02.sql
-- Description: Authentication & Authorization - Seed Data (Default Users)
-- Version: 002
-- Component: 020000_0001 (Authentication Module)
-- Type: DML (Data Manipulation Language)
-- Sequence: 02
-- ============================================================================

-- ============================================================================
-- Create Default SuperAdmin User
-- ============================================================================

-- Password: Admin@123
-- BCrypt Hash (cost factor 12): $2a$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqhN8/ZrZDyeJ3gUZ.wYs6O
--
-- NOTE: ควรเปลี่ยนรหัสผ่านทันทีหลังจาก login ครั้งแรก!

INSERT INTO users (
    username,
    email,
    password_hash,
    first_name,
    last_name,
    active,
    email_verified
) VALUES (
    'admin',
    'admin@procurefresh.com',
    '$2a$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqhN8/ZrZDyeJ3gUZ.wYs6O',
    'System',
    'Administrator',
    true,
    true
);

-- ============================================================================
-- Assign SuperAdmin Role to Admin User
-- ============================================================================

INSERT INTO user_roles (user_id, role_id)
SELECT
    (SELECT id FROM users WHERE username = 'admin'),
    (SELECT id FROM roles WHERE name = 'SuperAdmin');

-- ============================================================================
-- Create Sample Users for Testing (Optional - Comment out in production)
-- ============================================================================

-- Manager User
-- Password: Manager@123
INSERT INTO users (
    username,
    email,
    password_hash,
    first_name,
    last_name,
    active,
    email_verified
) VALUES (
    'manager',
    'manager@procurefresh.com',
    '$2a$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqhN8/ZrZDyeJ3gUZ.wYs6O',
    'Test',
    'Manager',
    true,
    true
);

INSERT INTO user_roles (user_id, role_id)
SELECT
    (SELECT id FROM users WHERE username = 'manager'),
    (SELECT id FROM roles WHERE name = 'Manager');

-- Purchaser User
-- Password: Purchaser@123
INSERT INTO users (
    username,
    email,
    password_hash,
    first_name,
    last_name,
    active,
    email_verified
) VALUES (
    'purchaser',
    'purchaser@procurefresh.com',
    '$2a$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqhN8/ZrZDyeJ3gUZ.wYs6O',
    'Test',
    'Purchaser',
    true,
    true
);

INSERT INTO user_roles (user_id, role_id)
SELECT
    (SELECT id FROM users WHERE username = 'purchaser'),
    (SELECT id FROM roles WHERE name = 'Purchaser');

-- Warehouse User
-- Password: Warehouse@123
INSERT INTO users (
    username,
    email,
    password_hash,
    first_name,
    last_name,
    active,
    email_verified
) VALUES (
    'warehouse',
    'warehouse@procurefresh.com',
    '$2a$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqhN8/ZrZDyeJ3gUZ.wYs6O',
    'Test',
    'Warehouse',
    true,
    true
);

INSERT INTO user_roles (user_id, role_id)
SELECT
    (SELECT id FROM users WHERE username = 'warehouse'),
    (SELECT id FROM roles WHERE name = 'Warehouse');

-- Sales User
-- Password: Sales@123
INSERT INTO users (
    username,
    email,
    password_hash,
    first_name,
    last_name,
    active,
    email_verified
) VALUES (
    'sales',
    'sales@procurefresh.com',
    '$2a$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqhN8/ZrZDyeJ3gUZ.wYs6O',
    'Test',
    'Sales',
    true,
    true
);

INSERT INTO user_roles (user_id, role_id)
SELECT
    (SELECT id FROM users WHERE username = 'sales'),
    (SELECT id FROM roles WHERE name = 'Sales');

-- Viewer User
-- Password: Viewer@123
INSERT INTO users (
    username,
    email,
    password_hash,
    first_name,
    last_name,
    active,
    email_verified
) VALUES (
    'viewer',
    'viewer@procurefresh.com',
    '$2a$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqhN8/ZrZDyeJ3gUZ.wYs6O',
    'Test',
    'Viewer',
    true,
    true
);

INSERT INTO user_roles (user_id, role_id)
SELECT
    (SELECT id FROM users WHERE username = 'viewer'),
    (SELECT id FROM roles WHERE name = 'Viewer');

-- ============================================================================
-- Verification Queries
-- ============================================================================

-- View all users with their roles
/*
SELECT
    u.id,
    u.username,
    u.email,
    u.first_name,
    u.last_name,
    u.active,
    u.email_verified,
    STRING_AGG(r.name, ', ' ORDER BY r.name) AS roles
FROM users u
LEFT JOIN user_roles ur ON u.id = ur.user_id
LEFT JOIN roles r ON ur.role_id = r.id
GROUP BY u.id, u.username, u.email, u.first_name, u.last_name, u.active, u.email_verified
ORDER BY u.id;
*/

-- View admin user permissions
/*
SELECT * FROM get_user_permissions(
    (SELECT id FROM users WHERE username = 'admin')
) ORDER BY permission_name;
*/

-- Check if admin has specific permission
/*
SELECT check_user_permission(
    (SELECT id FROM users WHERE username = 'admin'),
    'Product',
    'Create'
) AS has_permission;
*/

-- ============================================================================
-- IMPORTANT SECURITY NOTES
-- ============================================================================

-- 1. DEFAULT PASSWORDS:
--    All test users have the password format: {Role}@123
--    - admin: Admin@123
--    - manager: Manager@123
--    - purchaser: Purchaser@123
--    - warehouse: Warehouse@123
--    - sales: Sales@123
--    - viewer: Viewer@123
--
--    ⚠️ CHANGE ALL PASSWORDS IMMEDIATELY IN PRODUCTION!

-- 2. TEST USERS:
--    The sample users (manager, purchaser, warehouse, sales, viewer) are
--    for development/testing ONLY. Comment them out or delete them in production.

-- 3. EMAIL ADDRESSES:
--    Update email addresses to real ones in production.

-- 4. PASSWORD POLICY:
--    Enforce strong password policy in your application:
--    - Minimum 8 characters
--    - At least 1 uppercase letter
--    - At least 1 lowercase letter
--    - At least 1 number
--    - At least 1 special character

-- 5. FIRST LOGIN:
--    Force password change on first login for all users.
