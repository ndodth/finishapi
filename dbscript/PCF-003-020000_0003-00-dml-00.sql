-- =============================================
-- Script: PCF-003-020000_0003-00-dml-00.sql
-- Description: Clear all Auth module data before re-seeding
-- Created: 2025-10-14
-- =============================================

-- Disable FK checks temporarily to avoid constraint errors
SET session_replication_role = 'replica';

-- Clear all Auth tables in dependency order (child tables first)
TRUNCATE TABLE role_permissions CASCADE;
TRUNCATE TABLE user_permissions CASCADE;
TRUNCATE TABLE user_roles CASCADE;
TRUNCATE TABLE user_sessions CASCADE;
TRUNCATE TABLE refresh_tokens CASCADE;
TRUNCATE TABLE login_history CASCADE;
TRUNCATE TABLE audit_logs CASCADE;
TRUNCATE TABLE permissions CASCADE;
TRUNCATE TABLE roles CASCADE;
TRUNCATE TABLE users CASCADE;

-- Clear key tracking tables for Auth module
DELETE FROM key_generated WHERE key_table IN (
    'users', 'roles', 'permissions',
    'audit_logs', 'login_history', 'refresh_tokens'
);

DELETE FROM key_parent_tracker WHERE parent_table IN (
    'users', 'roles'
);

-- Clear existing key configurations for Auth module
DELETE FROM key_config_child WHERE parent_table IN ('users', 'roles');
DELETE FROM key_config WHERE key_table IN (
    'users', 'roles', 'permissions',
    'audit_logs', 'login_history', 'refresh_tokens'
);

-- Re-enable FK checks
SET session_replication_role = 'origin';

-- Confirmation message
DO $$
BEGIN
    RAISE NOTICE 'Auth module data cleared successfully';
    RAISE NOTICE 'Ready for key configuration and data seeding';
END $$;
