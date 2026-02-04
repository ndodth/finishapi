-- ============================================================================
-- TEST SCRIPT: Authentication & Authorization System
-- Description: ทดสอบการทำงานของ database scripts ทั้งหมด
-- ============================================================================

\echo '=================================='
\echo 'Starting Authentication System Tests'
\echo '==================================\n'

-- ============================================================================
-- Test 1: Check Tables Created
-- ============================================================================
\echo 'Test 1: Checking if all tables exist...'

SELECT
    table_name,
    CASE WHEN table_name IN (
        'users', 'roles', 'permissions', 'user_roles', 'role_permissions',
        'user_permissions', 'refresh_tokens', 'user_sessions', 'login_history',
        'audit_logs', 'password_reset_requests', 'email_verification_requests'
    ) THEN '✓ EXISTS' ELSE '✗ MISSING' END AS status
FROM information_schema.tables
WHERE table_schema = 'public'
AND table_name IN (
    'users', 'roles', 'permissions', 'user_roles', 'role_permissions',
    'user_permissions', 'refresh_tokens', 'user_sessions', 'login_history',
    'audit_logs', 'password_reset_requests', 'email_verification_requests'
)
ORDER BY table_name;

\echo '\n'

-- ============================================================================
-- Test 2: Check Seed Data - Roles
-- ============================================================================
\echo 'Test 2: Checking roles seed data...'

SELECT
    id,
    name,
    display_name,
    is_system_role,
    CASE WHEN is_system_role THEN '(SYSTEM)' ELSE '' END AS note
FROM roles
ORDER BY id;

\echo '\nExpected: 7 roles (SuperAdmin, Admin, Manager, Purchaser, Warehouse, Sales, Viewer)\n'

-- ============================================================================
-- Test 3: Check Seed Data - Permissions Count
-- ============================================================================
\echo 'Test 3: Checking permissions seed data...'

SELECT
    resource,
    COUNT(*) AS permission_count,
    STRING_AGG(action, ', ' ORDER BY action) AS actions
FROM permissions
GROUP BY resource
ORDER BY resource;

\echo '\nExpected: 65+ permissions across multiple resources\n'

-- ============================================================================
-- Test 4: Check Seed Data - Users
-- ============================================================================
\echo 'Test 4: Checking default users...'

SELECT
    id,
    username,
    email,
    CASE
        WHEN is_active THEN '✓ Active'
        ELSE '✗ Inactive'
    END AS status,
    CASE
        WHEN is_email_verified THEN '✓ Verified'
        ELSE '✗ Not Verified'
    END AS email_status
FROM users
ORDER BY id;

\echo '\nExpected: 6 users (admin + 5 test users)\n'

-- ============================================================================
-- Test 5: Check Role-Permission Assignments
-- ============================================================================
\echo 'Test 5: Checking role-permission assignments...'

SELECT
    r.name AS role_name,
    COUNT(rp.permission_id) AS permission_count
FROM roles r
LEFT JOIN role_permissions rp ON r.id = rp.role_id
GROUP BY r.id, r.name
ORDER BY permission_count DESC, r.name;

\echo '\nExpected: SuperAdmin should have most permissions\n'

-- ============================================================================
-- Test 6: Check User-Role Assignments
-- ============================================================================
\echo 'Test 6: Checking user-role assignments...'

SELECT
    u.username,
    STRING_AGG(r.name, ', ' ORDER BY r.name) AS roles
FROM users u
LEFT JOIN user_roles ur ON u.id = ur.user_id
LEFT JOIN roles r ON ur.role_id = r.id
GROUP BY u.id, u.username
ORDER BY u.id;

\echo '\n'

-- ============================================================================
-- Test 7: Test get_user_permissions Function
-- ============================================================================
\echo 'Test 7: Testing get_user_permissions function for admin user...'

SELECT
    permission_name,
    is_granted,
    expires_at
FROM get_user_permissions(
    (SELECT id FROM users WHERE username = 'admin')
)
ORDER BY permission_name
LIMIT 10;

\echo '\nShowing first 10 permissions... (admin should have all permissions)\n'

-- ============================================================================
-- Test 8: Test check_user_permission Function
-- ============================================================================
\echo 'Test 8: Testing check_user_permission function...'

WITH test_cases AS (
    SELECT
        'admin' AS username,
        'Product' AS resource,
        'Create' AS action
    UNION ALL
    SELECT 'viewer', 'Product', 'Create'
    UNION ALL
    SELECT 'admin', 'User', 'Delete'
    UNION ALL
    SELECT 'sales', 'SalesOrder', 'Create'
)
SELECT
    tc.username,
    tc.resource || '.' || tc.action AS permission,
    CASE
        WHEN check_user_permission(
            (SELECT id FROM users WHERE username = tc.username),
            tc.resource,
            tc.action
        ) THEN '✓ GRANTED'
        ELSE '✗ DENIED'
    END AS result
FROM test_cases tc;

\echo '\nExpected:'
\echo '  - admin.Product.Create: GRANTED'
\echo '  - viewer.Product.Create: DENIED'
\echo '  - admin.User.Delete: GRANTED'
\echo '  - sales.SalesOrder.Create: GRANTED\n'

-- ============================================================================
-- Test 9: Test get_user_roles Function
-- ============================================================================
\echo 'Test 9: Testing get_user_roles function...'

SELECT
    u.username,
    STRING_AGG(r.role_name, ', ') AS roles
FROM users u
CROSS JOIN LATERAL get_user_roles(u.id) r
GROUP BY u.username
ORDER BY u.username;

\echo '\n'

-- ============================================================================
-- Test 10: Test Triggers - Insert User
-- ============================================================================
\echo 'Test 10: Testing triggers with test user creation...'

-- Insert test user (ID should be auto-generated)
INSERT INTO users (username, email, password_hash, first_name, last_name, is_active, is_email_verified)
VALUES ('test_trigger', 'test@trigger.com', '$2a$12$test', 'Test', 'Trigger', true, true)
RETURNING id, username, created_at, updated_at;

\echo '\nExpected: ID auto-generated, created_at and updated_at populated\n'

-- Clean up test user
DELETE FROM users WHERE username = 'test_trigger';

\echo 'Test user deleted.\n'

-- ============================================================================
-- Test 11: Check Indexes
-- ============================================================================
\echo 'Test 11: Checking indexes...'

SELECT
    schemaname,
    tablename,
    indexname,
    indexdef
FROM pg_indexes
WHERE schemaname = 'public'
AND tablename IN ('users', 'roles', 'permissions', 'user_roles', 'role_permissions')
ORDER BY tablename, indexname;

\echo '\n'

-- ============================================================================
-- Test 12: Check Constraints
-- ============================================================================
\echo 'Test 12: Checking constraints...'

SELECT
    tc.table_name,
    tc.constraint_name,
    tc.constraint_type
FROM information_schema.table_constraints tc
WHERE tc.table_schema = 'public'
AND tc.table_name IN ('users', 'roles', 'permissions')
ORDER BY tc.table_name, tc.constraint_type, tc.constraint_name;

\echo '\n'

-- ============================================================================
-- Summary
-- ============================================================================
\echo '=================================='
\echo 'Test Summary'
\echo '==================================\n'

SELECT
    'Total Tables' AS metric,
    COUNT(*)::text AS value
FROM information_schema.tables
WHERE table_schema = 'public'
AND table_name IN (
    'users', 'roles', 'permissions', 'user_roles', 'role_permissions',
    'user_permissions', 'refresh_tokens', 'user_sessions', 'login_history',
    'audit_logs', 'password_reset_requests', 'email_verification_requests'
)
UNION ALL
SELECT
    'Total Roles',
    COUNT(*)::text
FROM roles
UNION ALL
SELECT
    'Total Permissions',
    COUNT(*)::text
FROM permissions
UNION ALL
SELECT
    'Total Users',
    COUNT(*)::text
FROM users
UNION ALL
SELECT
    'Total Role-Permission Mappings',
    COUNT(*)::text
FROM role_permissions
UNION ALL
SELECT
    'Total User-Role Mappings',
    COUNT(*)::text
FROM user_roles;

\echo '\n=================================='
\echo 'All Tests Completed!'
\echo '==================================\n'
