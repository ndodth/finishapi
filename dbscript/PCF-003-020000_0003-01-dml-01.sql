-- =============================================
-- Script: PCF-003-020000_0003-01-dml-01.sql
-- Description: Insert key_config for Auth standalone tables
-- Created: 2025-10-14
-- Note: Triggers will be auto-created by trg_set_key_table
-- =============================================

-- Insert key configuration for users table
-- Format: USR-202504-0001 (monthly reset)
INSERT INTO key_config (
    key_table,
    key_column,
    prefix,
    separator,
    key_format,
    run_size,
    reset_by,
    active,
    created_at,
    updated_at
) VALUES (
    'users',
    'id',
    'USR',
    '-',
    '{PREFIX}{SEPARATOR}{YEAR}{MONTH}{SEPARATOR}{RUNNO}',
    4,
    'month',
    TRUE,
    NOW(),
    NOW()
);

-- Insert key configuration for roles table
-- Format: ROL-001 (no reset)
INSERT INTO key_config (
    key_table,
    key_column,
    prefix,
    separator,
    key_format,
    run_size,
    reset_by,
    active,
    created_at,
    updated_at
) VALUES (
    'roles',
    'id',
    'ROL',
    '-',
    '{PREFIX}{SEPARATOR}{RUNNO}',
    3,
    'none',
    TRUE,
    NOW(),
    NOW()
);

-- Insert key configuration for permissions table
-- Format: PER-001 (no reset)
INSERT INTO key_config (
    key_table,
    key_column,
    prefix,
    separator,
    key_format,
    run_size,
    reset_by,
    active,
    created_at,
    updated_at
) VALUES (
    'permissions',
    'id',
    'PER',
    '-',
    '{PREFIX}{SEPARATOR}{RUNNO}',
    3,
    'none',
    TRUE,
    NOW(),
    NOW()
);

-- Insert key configuration for audit_logs table
-- Format: AUD-20250414-00001 (daily reset)
INSERT INTO key_config (
    key_table,
    key_column,
    prefix,
    separator,
    key_format,
    run_size,
    reset_by,
    active,
    created_at,
    updated_at
) VALUES (
    'audit_logs',
    'id',
    'AUD',
    '-',
    '{PREFIX}{SEPARATOR}{YEAR}{MONTH}{DAY}{SEPARATOR}{RUNNO}',
    5,
    'day',
    TRUE,
    NOW(),
    NOW()
);

-- Insert key configuration for login_history table
-- Format: LOG-20250414-00001 (daily reset)
INSERT INTO key_config (
    key_table,
    key_column,
    prefix,
    separator,
    key_format,
    run_size,
    reset_by,
    active,
    created_at,
    updated_at
) VALUES (
    'login_history',
    'id',
    'LOG',
    '-',
    '{PREFIX}{SEPARATOR}{YEAR}{MONTH}{DAY}{SEPARATOR}{RUNNO}',
    5,
    'day',
    TRUE,
    NOW(),
    NOW()
);

-- Insert key configuration for refresh_tokens table
-- Format: RTK-20250414-00001 (daily reset)
INSERT INTO key_config (
    key_table,
    key_column,
    prefix,
    separator,
    key_format,
    run_size,
    reset_by,
    active,
    created_at,
    updated_at
) VALUES (
    'refresh_tokens',
    'id',
    'RTK',
    '-',
    '{PREFIX}{SEPARATOR}{YEAR}{MONTH}{DAY}{SEPARATOR}{RUNNO}',
    5,
    'day',
    TRUE,
    NOW(),
    NOW()
);

-- Confirmation message
DO $$
BEGIN
    RAISE NOTICE 'Key configurations inserted successfully for 6 standalone tables';
    RAISE NOTICE 'Triggers will be auto-created for: users, roles, permissions, audit_logs, login_history, refresh_tokens';
END $$;
