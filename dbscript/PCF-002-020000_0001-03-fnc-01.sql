-- ============================================================================
-- Script: PCF-002-020000_0001-03-fnc-01.sql
-- Description: Authentication & Authorization - Helper Functions
-- Version: 002
-- Component: 020000_0001 (Authentication Module)
-- Type: FNC (Functions)
-- Sequence: 01
-- ============================================================================

-- ============================================================================
-- Function: get_user_permissions
-- Description: ดึงสิทธิ์ทั้งหมดของ user (รวม role permissions + user permissions)
-- Parameters: p_user_id BIGINT - รหัสผู้ใช้งาน
-- Returns: TABLE (permission_name VARCHAR, granted BOOLEAN, expires_at TIMESTAMPTZ)
-- ============================================================================
CREATE OR REPLACE FUNCTION get_user_permissions(p_user_id BIGINT)
RETURNS TABLE (
    permission_name TEXT,
    granted BOOLEAN,
    expires_at TIMESTAMPTZ
) AS $$
BEGIN
    RETURN QUERY
    WITH role_perms AS (
        -- สิทธิ์ที่ได้จาก roles
        SELECT DISTINCT
            p.resource || '.' || p.action AS permission_name,
            true AS granted,
            NULL::TIMESTAMPTZ AS expires_at
        FROM user_roles ur
        JOIN role_permissions rp ON ur.role_id = rp.role_id
        JOIN permissions p ON rp.permission_id = p.id
        WHERE ur.user_id = p_user_id
    ),
    user_perms AS (
        -- สิทธิ์เฉพาะบุคคล (overrides)
        SELECT
            p.resource || '.' || p.action AS permission_name,
            up.granted,
            up.expires_at
        FROM user_permissions up
        JOIN permissions p ON up.permission_id = p.id
        WHERE up.user_id = p_user_id
          AND (up.expires_at IS NULL OR up.expires_at > CURRENT_TIMESTAMP)
    )
    -- รวมสิทธิ์ โดย user permissions จะ override role permissions
    SELECT
        COALESCE(up.permission_name, rp.permission_name) AS permission_name,
        COALESCE(up.granted, rp.granted) AS granted,
        up.expires_at
    FROM role_perms rp
    FULL OUTER JOIN user_perms up ON rp.permission_name = up.permission_name
    WHERE COALESCE(up.granted, rp.granted) = true;
END;
$$ LANGUAGE plpgsql STABLE;

COMMENT ON FUNCTION get_user_permissions(BIGINT) IS
'ดึงสิทธิ์ทั้งหมดของ user โดยรวม role permissions และ user permissions (overrides)';

-- ============================================================================
-- Function: check_user_permission
-- Description: ตรวจสอบว่า user มีสิทธิ์หรือไม่
-- Parameters:
--   p_user_id BIGINT - รหัสผู้ใช้งาน
--   p_resource VARCHAR - resource ที่ต้องการเข้าถึง
--   p_action VARCHAR - action ที่ต้องการทำ
-- Returns: BOOLEAN - true ถ้ามีสิทธิ์, false ถ้าไม่มีสิทธิ์
-- ============================================================================
CREATE OR REPLACE FUNCTION check_user_permission(
    p_user_id BIGINT,
    p_resource VARCHAR,
    p_action VARCHAR
)
RETURNS BOOLEAN AS $$
DECLARE
    v_has_permission BOOLEAN := false;
    v_permission_name VARCHAR;
BEGIN
    v_permission_name := p_resource || '.' || p_action;

    -- ตรวจสอบจาก user_permissions ก่อน (override)
    SELECT up.granted INTO v_has_permission
    FROM user_permissions up
    JOIN permissions p ON up.permission_id = p.id
    WHERE up.user_id = p_user_id
      AND p.resource = p_resource
      AND p.action = p_action
      AND (up.expires_at IS NULL OR up.expires_at > CURRENT_TIMESTAMP);

    -- ถ้าไม่มี user permission ให้ตรวจสอบจาก role permissions
    IF v_has_permission IS NULL THEN
        SELECT EXISTS (
            SELECT 1
            FROM user_roles ur
            JOIN role_permissions rp ON ur.role_id = rp.role_id
            JOIN permissions p ON rp.permission_id = p.id
            WHERE ur.user_id = p_user_id
              AND p.resource = p_resource
              AND p.action = p_action
        ) INTO v_has_permission;
    END IF;

    RETURN COALESCE(v_has_permission, false);
END;
$$ LANGUAGE plpgsql STABLE;

COMMENT ON FUNCTION check_user_permission(BIGINT, VARCHAR, VARCHAR) IS
'ตรวจสอบว่า user มีสิทธิ์ทำ action กับ resource หรือไม่';

-- ============================================================================
-- Function: get_user_roles
-- Description: ดึง roles ทั้งหมดของ user
-- Parameters: p_user_id BIGINT - รหัสผู้ใช้งาน
-- Returns: TABLE (role_id BIGINT, role_name VARCHAR, display_name VARCHAR)
-- ============================================================================
CREATE OR REPLACE FUNCTION get_user_roles(p_user_id BIGINT)
RETURNS TABLE (
    role_id BIGINT,
    role_name VARCHAR,
    display_name VARCHAR
) AS $$
BEGIN
    RETURN QUERY
    SELECT
        r.id,
        r.name,
        r.display_name
    FROM user_roles ur
    JOIN roles r ON ur.role_id = r.id
    WHERE ur.user_id = p_user_id
    ORDER BY r.name;
END;
$$ LANGUAGE plpgsql STABLE;

COMMENT ON FUNCTION get_user_roles(BIGINT) IS
'ดึง roles ทั้งหมดของ user';

-- ============================================================================
-- Function: revoke_user_refresh_tokens
-- Description: Revoke refresh tokens ทั้งหมดของ user
-- Parameters: p_user_id BIGINT - รหัสผู้ใช้งาน
-- Returns: INTEGER - จำนวน tokens ที่ถูก revoke
-- ============================================================================
CREATE OR REPLACE FUNCTION revoke_user_refresh_tokens(p_user_id BIGINT)
RETURNS INTEGER AS $$
DECLARE
    v_count INTEGER;
BEGIN
    UPDATE refresh_tokens
    SET revoked_at = CURRENT_TIMESTAMP
    WHERE user_id = p_user_id
      AND revoked_at IS NULL
      AND expires_at > CURRENT_TIMESTAMP;

    GET DIAGNOSTICS v_count = ROW_COUNT;
    RETURN v_count;
END;
$$ LANGUAGE plpgsql;

COMMENT ON FUNCTION revoke_user_refresh_tokens(BIGINT) IS
'Revoke refresh tokens ทั้งหมดของ user (สำหรับ logout all devices)';

-- ============================================================================
-- Function: cleanup_expired_tokens
-- Description: ลบ tokens ที่หมดอายุ
-- Parameters: ไม่มี
-- Returns: INTEGER - จำนวน tokens ที่ถูกลบ
-- ============================================================================
CREATE OR REPLACE FUNCTION cleanup_expired_tokens()
RETURNS INTEGER AS $$
DECLARE
    v_count INTEGER;
BEGIN
    -- ลบ refresh tokens ที่หมดอายุแล้วเกิน 30 วัน
    DELETE FROM refresh_tokens
    WHERE expires_at < CURRENT_TIMESTAMP - INTERVAL '30 days';

    GET DIAGNOSTICS v_count = ROW_COUNT;

    -- ลบ password reset tokens ที่หมดอายุแล้วเกิน 7 วัน
    DELETE FROM password_reset_requests
    WHERE expires_at < CURRENT_TIMESTAMP - INTERVAL '7 days';

    -- ลบ email verification tokens ที่หมดอายุแล้วเกิน 7 วัน
    DELETE FROM email_verification_requests
    WHERE expires_at < CURRENT_TIMESTAMP - INTERVAL '7 days';

    RETURN v_count;
END;
$$ LANGUAGE plpgsql;

COMMENT ON FUNCTION cleanup_expired_tokens() IS
'ลบ tokens ที่หมดอายุ (ควร run เป็น scheduled job)';

-- ============================================================================
-- Function: log_user_activity
-- Description: บันทึก activity ของ user ลง audit_logs
-- Parameters:
--   p_user_id BIGINT - รหัสผู้ใช้งาน
--   p_action VARCHAR - action ที่ทำ
--   p_resource VARCHAR - resource ที่เข้าถึง
--   p_resource_id VARCHAR - ID ของ resource
--   p_operation VARCHAR - operation type
--   p_old_values JSONB - ค่าเดิม
--   p_new_values JSONB - ค่าใหม่
--   p_ip_address VARCHAR - IP address
-- Returns: BIGINT - ID ของ audit log
-- ============================================================================
CREATE OR REPLACE FUNCTION log_user_activity(
    p_user_id BIGINT,
    p_action VARCHAR,
    p_resource VARCHAR,
    p_resource_id VARCHAR,
    p_operation VARCHAR,
    p_old_values JSONB DEFAULT NULL,
    p_new_values JSONB DEFAULT NULL,
    p_ip_address VARCHAR DEFAULT NULL
)
RETURNS BIGINT AS $$
DECLARE
    v_audit_id BIGINT;
    v_username VARCHAR;
BEGIN
    -- ดึง username
    SELECT username INTO v_username
    FROM users
    WHERE id = p_user_id;

    -- สร้าง audit log
    INSERT INTO audit_logs (
        user_id,
        username,
        action,
        resource,
        resource_id,
        operation,
        old_values,
        new_values,
        ip_address,
        created_at
    ) VALUES (
        p_user_id,
        v_username,
        p_action,
        p_resource,
        p_resource_id,
        p_operation,
        p_old_values,
        p_new_values,
        p_ip_address,
        CURRENT_TIMESTAMP
    )
    RETURNING id INTO v_audit_id;

    RETURN v_audit_id;
END;
$$ LANGUAGE plpgsql;

COMMENT ON FUNCTION log_user_activity IS
'บันทึก activity ของ user ลง audit_logs';

-- ============================================================================
-- Function: get_active_sessions_count
-- Description: นับจำนวน active sessions ของ user
-- Parameters: p_user_id BIGINT - รหัสผู้ใช้งาน
-- Returns: INTEGER - จำนวน active sessions
-- ============================================================================
CREATE OR REPLACE FUNCTION get_active_sessions_count(p_user_id BIGINT)
RETURNS INTEGER AS $$
DECLARE
    v_count INTEGER;
BEGIN
    SELECT COUNT(*)::INTEGER INTO v_count
    FROM user_sessions
    WHERE user_id = p_user_id
      AND active = true
      AND expires_at > CURRENT_TIMESTAMP;

    RETURN COALESCE(v_count, 0);
END;
$$ LANGUAGE plpgsql STABLE;

COMMENT ON FUNCTION get_active_sessions_count(BIGINT) IS
'นับจำนวน active sessions ของ user';

-- ============================================================================
-- Function: is_user_locked
-- Description: ตรวจสอบว่า user ถูกล็อคหรือไม่
-- Parameters: p_user_id BIGINT - รหัสผู้ใช้งาน
-- Returns: BOOLEAN - true ถ้าถูกล็อค, false ถ้าไม่ถูกล็อค
-- ============================================================================
CREATE OR REPLACE FUNCTION is_user_locked(p_user_id BIGINT)
RETURNS BOOLEAN AS $$
DECLARE
    v_locked_until TIMESTAMPTZ;
BEGIN
    SELECT locked_until INTO v_locked_until
    FROM users
    WHERE id = p_user_id;

    RETURN (v_locked_until IS NOT NULL AND v_locked_until > CURRENT_TIMESTAMP);
END;
$$ LANGUAGE plpgsql STABLE;

COMMENT ON FUNCTION is_user_locked(BIGINT) IS
'ตรวจสอบว่า user ถูกล็อคหรือไม่';
