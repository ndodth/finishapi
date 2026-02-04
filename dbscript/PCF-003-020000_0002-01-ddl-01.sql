-- ============================================================================
-- Script: PCF-003-020000_0002-01-ddl-01.sql
-- Description: Migration - Convert Auth Tables IDs from BIGINT to VARCHAR(64)
-- Version: 003
-- Component: 020000_0002 (Authentication Module - Migration)
-- Type: DDL (Data Definition Language)
-- Sequence: 01
-- Date: 2025-10-10
-- ============================================================================

\echo 'Starting migration: BIGINT to VARCHAR(64) for ID columns'

-- ============================================================================
-- Step 1: Drop all Foreign Key Constraints
-- ============================================================================

\echo 'Step 1: Dropping foreign key constraints...'

-- audit_logs foreign keys
ALTER TABLE audit_logs DROP CONSTRAINT IF EXISTS fk_audit_logs_user;

-- login_history foreign keys
ALTER TABLE login_history DROP CONSTRAINT IF EXISTS fk_login_history_user;

-- password_reset_requests foreign keys
ALTER TABLE password_reset_requests DROP CONSTRAINT IF EXISTS fk_password_reset_requests_user;

-- email_verification_requests foreign keys
ALTER TABLE email_verification_requests DROP CONSTRAINT IF EXISTS fk_email_verification_requests_user;

-- refresh_tokens foreign keys
ALTER TABLE refresh_tokens DROP CONSTRAINT IF EXISTS fk_refresh_tokens_user;

-- user_sessions foreign keys
ALTER TABLE user_sessions DROP CONSTRAINT IF EXISTS fk_user_sessions_user;

-- user_roles foreign keys
ALTER TABLE user_roles DROP CONSTRAINT IF EXISTS fk_user_roles_user;
ALTER TABLE user_roles DROP CONSTRAINT IF EXISTS fk_user_roles_role;
ALTER TABLE user_roles DROP CONSTRAINT IF EXISTS fk_user_roles_assigned_by;

-- user_permissions foreign keys
ALTER TABLE user_permissions DROP CONSTRAINT IF EXISTS fk_user_permissions_user;
ALTER TABLE user_permissions DROP CONSTRAINT IF EXISTS fk_user_permissions_permission;
ALTER TABLE user_permissions DROP CONSTRAINT IF EXISTS fk_user_permissions_granted_by;

-- role_permissions foreign keys
ALTER TABLE role_permissions DROP CONSTRAINT IF EXISTS fk_role_permissions_role;
ALTER TABLE role_permissions DROP CONSTRAINT IF EXISTS fk_role_permissions_permission;
ALTER TABLE role_permissions DROP CONSTRAINT IF EXISTS fk_role_permissions_granted_by;

-- roles foreign keys
ALTER TABLE roles DROP CONSTRAINT IF EXISTS fk_roles_created_by;
ALTER TABLE roles DROP CONSTRAINT IF EXISTS fk_roles_updated_by;

-- users foreign keys (self-referencing)
ALTER TABLE users DROP CONSTRAINT IF EXISTS fk_users_created_by;
ALTER TABLE users DROP CONSTRAINT IF EXISTS fk_users_updated_by;

\echo 'Foreign key constraints dropped successfully'

-- ============================================================================
-- Step 2: Alter ID Columns from BIGINT to VARCHAR(64)
-- ============================================================================

\echo 'Step 2: Converting ID columns to VARCHAR(64)...'

-- users table
\echo '  Converting users table...'
ALTER TABLE users ALTER COLUMN id TYPE VARCHAR(64) USING id::VARCHAR(64);
ALTER TABLE users ALTER COLUMN created_by TYPE VARCHAR(64) USING created_by::VARCHAR(64);
ALTER TABLE users ALTER COLUMN updated_by TYPE VARCHAR(64) USING updated_by::VARCHAR(64);

-- roles table
\echo '  Converting roles table...'
ALTER TABLE roles ALTER COLUMN id TYPE VARCHAR(64) USING id::VARCHAR(64);
ALTER TABLE roles ALTER COLUMN created_by TYPE VARCHAR(64) USING created_by::VARCHAR(64);
ALTER TABLE roles ALTER COLUMN updated_by TYPE VARCHAR(64) USING updated_by::VARCHAR(64);

-- permissions table
\echo '  Converting permissions table...'
ALTER TABLE permissions ALTER COLUMN id TYPE VARCHAR(64) USING id::VARCHAR(64);

-- user_roles table
\echo '  Converting user_roles table...'
ALTER TABLE user_roles ALTER COLUMN id TYPE VARCHAR(64) USING id::VARCHAR(64);
ALTER TABLE user_roles ALTER COLUMN user_id TYPE VARCHAR(64) USING user_id::VARCHAR(64);
ALTER TABLE user_roles ALTER COLUMN role_id TYPE VARCHAR(64) USING role_id::VARCHAR(64);
ALTER TABLE user_roles ALTER COLUMN assigned_by TYPE VARCHAR(64) USING assigned_by::VARCHAR(64);

-- role_permissions table
\echo '  Converting role_permissions table...'
ALTER TABLE role_permissions ALTER COLUMN id TYPE VARCHAR(64) USING id::VARCHAR(64);
ALTER TABLE role_permissions ALTER COLUMN role_id TYPE VARCHAR(64) USING role_id::VARCHAR(64);
ALTER TABLE role_permissions ALTER COLUMN permission_id TYPE VARCHAR(64) USING permission_id::VARCHAR(64);
ALTER TABLE role_permissions ALTER COLUMN granted_by TYPE VARCHAR(64) USING granted_by::VARCHAR(64);

-- user_permissions table
\echo '  Converting user_permissions table...'
ALTER TABLE user_permissions ALTER COLUMN id TYPE VARCHAR(64) USING id::VARCHAR(64);
ALTER TABLE user_permissions ALTER COLUMN user_id TYPE VARCHAR(64) USING user_id::VARCHAR(64);
ALTER TABLE user_permissions ALTER COLUMN permission_id TYPE VARCHAR(64) USING permission_id::VARCHAR(64);
ALTER TABLE user_permissions ALTER COLUMN granted_by TYPE VARCHAR(64) USING granted_by::VARCHAR(64);

-- refresh_tokens table
\echo '  Converting refresh_tokens table...'
ALTER TABLE refresh_tokens ALTER COLUMN id TYPE VARCHAR(64) USING id::VARCHAR(64);
ALTER TABLE refresh_tokens ALTER COLUMN user_id TYPE VARCHAR(64) USING user_id::VARCHAR(64);

-- user_sessions table
\echo '  Converting user_sessions table...'
ALTER TABLE user_sessions ALTER COLUMN id TYPE VARCHAR(64) USING id::VARCHAR(64);
ALTER TABLE user_sessions ALTER COLUMN user_id TYPE VARCHAR(64) USING user_id::VARCHAR(64);
ALTER TABLE user_sessions ALTER COLUMN refresh_token_id TYPE VARCHAR(64) USING refresh_token_id::VARCHAR(64);

-- login_history table
\echo '  Converting login_history table...'
ALTER TABLE login_history ALTER COLUMN id TYPE VARCHAR(64) USING id::VARCHAR(64);
ALTER TABLE login_history ALTER COLUMN user_id TYPE VARCHAR(64) USING user_id::VARCHAR(64);

-- audit_logs table
\echo '  Converting audit_logs table...'
ALTER TABLE audit_logs ALTER COLUMN id TYPE VARCHAR(64) USING id::VARCHAR(64);
ALTER TABLE audit_logs ALTER COLUMN user_id TYPE VARCHAR(64) USING user_id::VARCHAR(64);

-- password_reset_requests table
\echo '  Converting password_reset_requests table...'
ALTER TABLE password_reset_requests ALTER COLUMN id TYPE VARCHAR(64) USING id::VARCHAR(64);
ALTER TABLE password_reset_requests ALTER COLUMN user_id TYPE VARCHAR(64) USING user_id::VARCHAR(64);

-- email_verification_requests table
\echo '  Converting email_verification_requests table...'
ALTER TABLE email_verification_requests ALTER COLUMN id TYPE VARCHAR(64) USING id::VARCHAR(64);
ALTER TABLE email_verification_requests ALTER COLUMN user_id TYPE VARCHAR(64) USING user_id::VARCHAR(64);

\echo 'ID columns converted successfully'

-- ============================================================================
-- Step 3: Recreate Foreign Key Constraints
-- ============================================================================

\echo 'Step 3: Recreating foreign key constraints...'

-- users self-referencing foreign keys
ALTER TABLE users ADD CONSTRAINT fk_users_created_by
    FOREIGN KEY (created_by) REFERENCES users(id);

ALTER TABLE users ADD CONSTRAINT fk_users_updated_by
    FOREIGN KEY (updated_by) REFERENCES users(id);

-- roles foreign keys
ALTER TABLE roles ADD CONSTRAINT fk_roles_created_by
    FOREIGN KEY (created_by) REFERENCES users(id);

ALTER TABLE roles ADD CONSTRAINT fk_roles_updated_by
    FOREIGN KEY (updated_by) REFERENCES users(id);

-- user_roles foreign keys
ALTER TABLE user_roles ADD CONSTRAINT fk_user_roles_user
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE;

ALTER TABLE user_roles ADD CONSTRAINT fk_user_roles_role
    FOREIGN KEY (role_id) REFERENCES roles(id) ON DELETE CASCADE;

ALTER TABLE user_roles ADD CONSTRAINT fk_user_roles_assigned_by
    FOREIGN KEY (assigned_by) REFERENCES users(id);

-- role_permissions foreign keys
ALTER TABLE role_permissions ADD CONSTRAINT fk_role_permissions_role
    FOREIGN KEY (role_id) REFERENCES roles(id) ON DELETE CASCADE;

ALTER TABLE role_permissions ADD CONSTRAINT fk_role_permissions_permission
    FOREIGN KEY (permission_id) REFERENCES permissions(id) ON DELETE CASCADE;

ALTER TABLE role_permissions ADD CONSTRAINT fk_role_permissions_granted_by
    FOREIGN KEY (granted_by) REFERENCES users(id);

-- user_permissions foreign keys
ALTER TABLE user_permissions ADD CONSTRAINT fk_user_permissions_user
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE;

ALTER TABLE user_permissions ADD CONSTRAINT fk_user_permissions_permission
    FOREIGN KEY (permission_id) REFERENCES permissions(id) ON DELETE CASCADE;

ALTER TABLE user_permissions ADD CONSTRAINT fk_user_permissions_granted_by
    FOREIGN KEY (granted_by) REFERENCES users(id);

-- refresh_tokens foreign keys
ALTER TABLE refresh_tokens ADD CONSTRAINT fk_refresh_tokens_user
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE;

-- user_sessions foreign keys
ALTER TABLE user_sessions ADD CONSTRAINT fk_user_sessions_user
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE;

-- login_history foreign keys
ALTER TABLE login_history ADD CONSTRAINT fk_login_history_user
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE;

-- audit_logs foreign keys
ALTER TABLE audit_logs ADD CONSTRAINT fk_audit_logs_user
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE SET NULL;

-- password_reset_requests foreign keys
ALTER TABLE password_reset_requests ADD CONSTRAINT fk_password_reset_requests_user
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE;

-- email_verification_requests foreign keys
ALTER TABLE email_verification_requests ADD CONSTRAINT fk_email_verification_requests_user
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE;

\echo 'Foreign key constraints recreated successfully'

-- ============================================================================
-- Step 4: Verification
-- ============================================================================

\echo '\nStep 4: Verification...'

SELECT
    table_name,
    column_name,
    data_type,
    character_maximum_length
FROM information_schema.columns
WHERE table_schema = 'public'
AND table_name IN ('users', 'roles', 'permissions', 'user_roles', 'role_permissions',
                   'user_permissions', 'refresh_tokens', 'user_sessions', 'login_history',
                   'audit_logs', 'password_reset_requests', 'email_verification_requests')
AND column_name LIKE '%id'
ORDER BY table_name, column_name;

\echo '\nMigration completed successfully!'
\echo 'All ID columns have been converted from BIGINT to VARCHAR(64)'
