-- ============================================================================
-- Script: PCF-002-020000_0001-04-trg-01.sql
-- Description: Authentication & Authorization - Triggers
-- Version: 002
-- Component: 020000_0001 (Authentication Module)
-- Type: TRG (Triggers)
-- Sequence: 01
-- ============================================================================

-- ============================================================================
-- Trigger Function: trg_update_timestamp
-- Description: อัพเดท updated_at timestamp อัตโนมัติ
-- ============================================================================
CREATE OR REPLACE FUNCTION trg_update_timestamp()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- Apply to users table
CREATE TRIGGER trg_users_update_timestamp
    BEFORE UPDATE ON users
    FOR EACH ROW
    EXECUTE FUNCTION trg_update_timestamp();

-- Apply to roles table
CREATE TRIGGER trg_roles_update_timestamp
    BEFORE UPDATE ON roles
    FOR EACH ROW
    EXECUTE FUNCTION trg_update_timestamp();

-- ============================================================================
-- Trigger Function: trg_generate_user_id
-- Description: สร้าง ID อัตโนมัติสำหรับ users
-- ============================================================================
CREATE OR REPLACE FUNCTION trg_generate_user_id()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.id IS NULL THEN
        SELECT COALESCE(MAX(id), 0) + 1 INTO NEW.id FROM users;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_users_generate_id
    BEFORE INSERT ON users
    FOR EACH ROW
    EXECUTE FUNCTION trg_generate_user_id();

-- ============================================================================
-- Trigger Function: trg_generate_role_id
-- Description: สร้าง ID อัตโนมัติสำหรับ roles
-- ============================================================================
CREATE OR REPLACE FUNCTION trg_generate_role_id()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.id IS NULL THEN
        SELECT COALESCE(MAX(id), 0) + 1 INTO NEW.id FROM roles;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_roles_generate_id
    BEFORE INSERT ON roles
    FOR EACH ROW
    EXECUTE FUNCTION trg_generate_role_id();

-- ============================================================================
-- Trigger Function: trg_generate_permission_id
-- Description: สร้าง ID อัตโนมัติสำหรับ permissions
-- ============================================================================
CREATE OR REPLACE FUNCTION trg_generate_permission_id()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.id IS NULL THEN
        SELECT COALESCE(MAX(id), 0) + 1 INTO NEW.id FROM permissions;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_permissions_generate_id
    BEFORE INSERT ON permissions
    FOR EACH ROW
    EXECUTE FUNCTION trg_generate_permission_id();

-- ============================================================================
-- Trigger Function: trg_generate_refresh_token_id
-- Description: สร้าง ID อัตโนมัติสำหรับ refresh_tokens
-- ============================================================================
CREATE OR REPLACE FUNCTION trg_generate_refresh_token_id()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.id IS NULL THEN
        SELECT COALESCE(MAX(id), 0) + 1 INTO NEW.id FROM refresh_tokens;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_refresh_tokens_generate_id
    BEFORE INSERT ON refresh_tokens
    FOR EACH ROW
    EXECUTE FUNCTION trg_generate_refresh_token_id();

-- ============================================================================
-- Trigger Function: trg_generate_user_session_id
-- Description: สร้าง ID อัตโนมัติสำหรับ user_sessions
-- ============================================================================
CREATE OR REPLACE FUNCTION trg_generate_user_session_id()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.id IS NULL THEN
        SELECT COALESCE(MAX(id), 0) + 1 INTO NEW.id FROM user_sessions;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_user_sessions_generate_id
    BEFORE INSERT ON user_sessions
    FOR EACH ROW
    EXECUTE FUNCTION trg_generate_user_session_id();

-- ============================================================================
-- Trigger Function: trg_generate_login_history_id
-- Description: สร้าง ID อัตโนมัติสำหรับ login_history
-- ============================================================================
CREATE OR REPLACE FUNCTION trg_generate_login_history_id()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.id IS NULL THEN
        SELECT COALESCE(MAX(id), 0) + 1 INTO NEW.id FROM login_history;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_login_history_generate_id
    BEFORE INSERT ON login_history
    FOR EACH ROW
    EXECUTE FUNCTION trg_generate_login_history_id();

-- ============================================================================
-- Trigger Function: trg_generate_audit_log_id
-- Description: สร้าง ID อัตโนมัติสำหรับ audit_logs
-- ============================================================================
CREATE OR REPLACE FUNCTION trg_generate_audit_log_id()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.id IS NULL THEN
        SELECT COALESCE(MAX(id), 0) + 1 INTO NEW.id FROM audit_logs;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_audit_logs_generate_id
    BEFORE INSERT ON audit_logs
    FOR EACH ROW
    EXECUTE FUNCTION trg_generate_audit_log_id();

-- ============================================================================
-- Trigger Function: trg_generate_password_reset_id
-- Description: สร้าง ID อัตโนมัติสำหรับ password_reset_requests
-- ============================================================================
CREATE OR REPLACE FUNCTION trg_generate_password_reset_id()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.id IS NULL THEN
        SELECT COALESCE(MAX(id), 0) + 1 INTO NEW.id FROM password_reset_requests;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_password_reset_requests_generate_id
    BEFORE INSERT ON password_reset_requests
    FOR EACH ROW
    EXECUTE FUNCTION trg_generate_password_reset_id();

-- ============================================================================
-- Trigger Function: trg_generate_email_verification_id
-- Description: สร้าง ID อัตโนมัติสำหรับ email_verification_requests
-- ============================================================================
CREATE OR REPLACE FUNCTION trg_generate_email_verification_id()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.id IS NULL THEN
        SELECT COALESCE(MAX(id), 0) + 1 INTO NEW.id FROM email_verification_requests;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_email_verification_requests_generate_id
    BEFORE INSERT ON email_verification_requests
    FOR EACH ROW
    EXECUTE FUNCTION trg_generate_email_verification_id();

-- ============================================================================
-- Trigger Function: trg_reset_failed_login_on_success
-- Description: Reset failed_login_attempts เมื่อ login สำเร็จ
-- ============================================================================
CREATE OR REPLACE FUNCTION trg_reset_failed_login_on_success()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.last_login_at IS DISTINCT FROM OLD.last_login_at AND NEW.last_login_at IS NOT NULL THEN
        NEW.failed_login_attempts := 0;
        NEW.locked_until := NULL;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_users_reset_failed_login
    BEFORE UPDATE ON users
    FOR EACH ROW
    EXECUTE FUNCTION trg_reset_failed_login_on_success();

-- ============================================================================
-- Trigger Function: trg_deactivate_sessions_on_logout
-- Description: ปิด sessions ทั้งหมดเมื่อ user ถูก deactivate
-- ============================================================================
CREATE OR REPLACE FUNCTION trg_deactivate_sessions_on_logout()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.active = false AND OLD.active = true THEN
        UPDATE user_sessions
        SET active = false
        WHERE user_id = NEW.id AND active = true;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_users_deactivate_sessions
    AFTER UPDATE ON users
    FOR EACH ROW
    EXECUTE FUNCTION trg_deactivate_sessions_on_logout();

-- ============================================================================
-- Comments
-- ============================================================================
COMMENT ON FUNCTION trg_update_timestamp() IS
'Trigger function: อัพเดท updated_at timestamp อัตโนมัติ';

COMMENT ON FUNCTION trg_generate_user_id() IS
'Trigger function: สร้าง ID อัตโนมัติสำหรับ users';

COMMENT ON FUNCTION trg_generate_role_id() IS
'Trigger function: สร้าง ID อัตโนมัติสำหรับ roles';

COMMENT ON FUNCTION trg_generate_permission_id() IS
'Trigger function: สร้าง ID อัตโนมัติสำหรับ permissions';

COMMENT ON FUNCTION trg_reset_failed_login_on_success() IS
'Trigger function: Reset failed_login_attempts เมื่อ login สำเร็จ';

COMMENT ON FUNCTION trg_deactivate_sessions_on_logout() IS
'Trigger function: ปิด sessions ทั้งหมดเมื่อ user ถูก deactivate';
