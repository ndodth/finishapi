-- =============================================
-- Script: PCF-003-020000_0003-02-dml-02.sql
-- Description: Insert key_config_child for Auth parent-child tables
-- Created: 2025-10-14
-- Note: Triggers will be auto-created by trg_set_parent_child_table
-- =============================================

-- Insert key configuration for user_roles (parent: users)
-- Format: USR-202504-0001-001
INSERT INTO key_config_child (
    parent_table,
    child_table,
    parent_key_column,
    child_key_column,
    child_parent_key_column,
    runno_size,
    separator,
    status_column,
    allowed_statuses,
    cleanup_statuses,
    active,
    created_at,
    updated_at
) VALUES (
    'users',
    'user_roles',
    'id',
    'id',
    'user_id',
    3,
    '-',
    'active',
    ARRAY['true']::TEXT[],
    ARRAY['false']::TEXT[],
    TRUE,
    NOW(),
    NOW()
);

-- Insert key configuration for user_permissions (parent: users)
-- Format: USR-202504-0001-001
INSERT INTO key_config_child (
    parent_table,
    child_table,
    parent_key_column,
    child_key_column,
    child_parent_key_column,
    runno_size,
    separator,
    status_column,
    allowed_statuses,
    cleanup_statuses,
    active,
    created_at,
    updated_at
) VALUES (
    'users',
    'user_permissions',
    'id',
    'id',
    'user_id',
    3,
    '-',
    'active',
    ARRAY['true']::TEXT[],
    ARRAY['false']::TEXT[],
    TRUE,
    NOW(),
    NOW()
);

-- Insert key configuration for user_sessions (parent: users)
-- Format: USR-202504-0001-001
INSERT INTO key_config_child (
    parent_table,
    child_table,
    parent_key_column,
    child_key_column,
    child_parent_key_column,
    runno_size,
    separator,
    status_column,
    allowed_statuses,
    cleanup_statuses,
    active,
    created_at,
    updated_at
) VALUES (
    'users',
    'user_sessions',
    'id',
    'id',
    'user_id',
    3,
    '-',
    'active',
    ARRAY['true']::TEXT[],
    ARRAY['false']::TEXT[],
    TRUE,
    NOW(),
    NOW()
);

-- Insert key configuration for role_permissions (parent: roles)
-- Format: ROL-001-001
INSERT INTO key_config_child (
    parent_table,
    child_table,
    parent_key_column,
    child_key_column,
    child_parent_key_column,
    runno_size,
    separator,
    status_column,
    allowed_statuses,
    cleanup_statuses,
    active,
    created_at,
    updated_at
) VALUES (
    'roles',
    'role_permissions',
    'id',
    'id',
    'role_id',
    3,
    '-',
    'active',
    ARRAY['true']::TEXT[],
    ARRAY['false']::TEXT[],
    TRUE,
    NOW(),
    NOW()
);

-- Confirmation message
DO $$
BEGIN
    RAISE NOTICE 'Key configurations inserted successfully for 4 parent-child tables';
    RAISE NOTICE 'Parent-child triggers will be auto-created for:';
    RAISE NOTICE '  - user_roles (parent: users)';
    RAISE NOTICE '  - user_permissions (parent: users)';
    RAISE NOTICE '  - user_sessions (parent: users)';
    RAISE NOTICE '  - role_permissions (parent: roles)';
END $$;
