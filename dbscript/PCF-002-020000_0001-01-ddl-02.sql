-- ============================================================================
-- Script: PCF-002-020000_0001-01-ddl-02.sql
-- Description: Authentication & Authorization - Audit and Session Tables
-- Version: 002
-- Component: 020000_0001 (Authentication Module)
-- Type: DDL (Data Definition Language)
-- Sequence: 02
-- ============================================================================

-- ============================================================================
-- Table: refresh_tokens
-- Description: JWT Refresh Tokens พร้อม Token Rotation
-- ============================================================================
CREATE TABLE refresh_tokens (
    id BIGINT NOT NULL,
    user_id BIGINT NOT NULL,
    token VARCHAR(512) UNIQUE NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    created_by_ip VARCHAR(45),
    revoked_at TIMESTAMPTZ,
    revoked_by_ip VARCHAR(45),
    replaced_by_token VARCHAR(512),
    device_info TEXT,
    CONSTRAINT pk_refresh_tokens PRIMARY KEY (id),
    CONSTRAINT fk_refresh_tokens_user FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

-- Indexes
CREATE INDEX idx_refresh_tokens_user_id ON refresh_tokens(user_id);
CREATE INDEX idx_refresh_tokens_token ON refresh_tokens(token);
CREATE INDEX idx_refresh_tokens_expires_at ON refresh_tokens(expires_at);
CREATE INDEX idx_refresh_tokens_revoked_at ON refresh_tokens(revoked_at);

-- Comments
COMMENT ON TABLE refresh_tokens IS 'JWT Refresh Tokens - ใช้ในการสร้าง access token ใหม่';
COMMENT ON COLUMN refresh_tokens.token IS 'Hashed refresh token (SHA256, 44 characters) - NOT plain text for security';
COMMENT ON COLUMN refresh_tokens.revoked_at IS 'เวลาที่ revoke token (NULL = active)';
COMMENT ON COLUMN refresh_tokens.replaced_by_token IS 'Hashed token ใหม่ที่แทนที่ token นี้ (token rotation)';

-- ============================================================================
-- Table: user_sessions
-- Description: Session Management - ติดตาม active sessions
-- ============================================================================
CREATE TABLE user_sessions (
    id BIGINT NOT NULL,
    user_id BIGINT NOT NULL,
    session_token VARCHAR(512) UNIQUE NOT NULL,
    refresh_token_id BIGINT,
    ip_address VARCHAR(45),
    user_agent TEXT,
    device_info TEXT,
    started_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    last_activity_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    expires_at TIMESTAMPTZ NOT NULL,
    active BOOLEAN DEFAULT true,
    CONSTRAINT pk_user_sessions PRIMARY KEY (id),
    CONSTRAINT fk_user_sessions_user FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE,
    CONSTRAINT fk_user_sessions_refresh_token FOREIGN KEY (refresh_token_id) REFERENCES refresh_tokens(id) ON DELETE CASCADE
);

-- Indexes
CREATE INDEX idx_user_sessions_user_id ON user_sessions(user_id);
CREATE INDEX idx_user_sessions_session_token ON user_sessions(session_token);
CREATE INDEX idx_user_sessions_active ON user_sessions(active);
CREATE INDEX idx_user_sessions_expires_at ON user_sessions(expires_at);

-- Comments
COMMENT ON TABLE user_sessions IS 'User Sessions - ติดตาม active sessions ของผู้ใช้งาน';
COMMENT ON COLUMN user_sessions.session_token IS 'Session token (included in JWT)';
COMMENT ON COLUMN user_sessions.last_activity_at IS 'เวลาที่มีการใช้งานล่าสุด';
COMMENT ON COLUMN user_sessions.active IS 'Session active หรือไม่ (logout = false)';

-- ============================================================================
-- Table: login_history
-- Description: ประวัติการเข้าสู่ระบบ (สำเร็จและไม่สำเร็จ)
-- ============================================================================
CREATE TABLE login_history (
    id BIGINT NOT NULL,
    user_id BIGINT,
    username VARCHAR(64),
    login_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    logout_at TIMESTAMPTZ,
    ip_address VARCHAR(45),
    user_agent TEXT,
    device_info TEXT,
    successful BOOLEAN DEFAULT true,
    failure_reason VARCHAR(256),
    session_token VARCHAR(512),
    CONSTRAINT pk_login_history PRIMARY KEY (id),
    CONSTRAINT fk_login_history_user FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

-- Indexes
CREATE INDEX idx_login_history_user_id ON login_history(user_id);
CREATE INDEX idx_login_history_login_at ON login_history(login_at);
CREATE INDEX idx_login_history_successful ON login_history(successful);
CREATE INDEX idx_login_history_session_token ON login_history(session_token);

-- Comments
COMMENT ON TABLE login_history IS 'ประวัติการเข้าสู่ระบบ - บันทึกทั้งสำเร็จและไม่สำเร็จ';
COMMENT ON COLUMN login_history.successful IS 'Login สำเร็จหรือไม่';
COMMENT ON COLUMN login_history.failure_reason IS 'เหตุผลที่ login ไม่สำเร็จ';

-- ============================================================================
-- Table: audit_logs
-- Description: บันทึกการทำงานทั้งหมดในระบบ
-- ============================================================================
CREATE TABLE audit_logs (
    id BIGINT NOT NULL,
    user_id BIGINT,
    username VARCHAR(64),
    action VARCHAR(64) NOT NULL,
    resource VARCHAR(64) NOT NULL,
    resource_id VARCHAR(64),
    operation VARCHAR(16) NOT NULL,
    old_values JSONB,
    new_values JSONB,
    ip_address VARCHAR(45),
    user_agent TEXT,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_audit_logs PRIMARY KEY (id),
    CONSTRAINT fk_audit_logs_user FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE SET NULL,
    CONSTRAINT chk_audit_logs_operation CHECK (operation IN ('CREATE', 'READ', 'UPDATE', 'DELETE', 'LOGIN', 'LOGOUT', 'PERMISSION_DENIED'))
);

-- Indexes
CREATE INDEX idx_audit_logs_user_id ON audit_logs(user_id);
CREATE INDEX idx_audit_logs_resource ON audit_logs(resource);
CREATE INDEX idx_audit_logs_resource_id ON audit_logs(resource_id);
CREATE INDEX idx_audit_logs_operation ON audit_logs(operation);
CREATE INDEX idx_audit_logs_created_at ON audit_logs(created_at);
CREATE INDEX idx_audit_logs_username ON audit_logs(username);

-- JSONB Indexes for faster queries on old_values and new_values
CREATE INDEX idx_audit_logs_old_values ON audit_logs USING gin(old_values);
CREATE INDEX idx_audit_logs_new_values ON audit_logs USING gin(new_values);

-- Comments
COMMENT ON TABLE audit_logs IS 'Audit Logs - บันทึกการทำงานทั้งหมดในระบบ';
COMMENT ON COLUMN audit_logs.action IS 'การกระทำที่ทำ (Resource.Action format)';
COMMENT ON COLUMN audit_logs.resource IS 'Resource/Table ที่เข้าถึง';
COMMENT ON COLUMN audit_logs.resource_id IS 'ID ของ resource ที่เข้าถึง';
COMMENT ON COLUMN audit_logs.operation IS 'ประเภทของการกระทำ (CREATE, READ, UPDATE, DELETE, etc.)';
COMMENT ON COLUMN audit_logs.old_values IS 'ค่าเดิมก่อนการแก้ไข (JSON format)';
COMMENT ON COLUMN audit_logs.new_values IS 'ค่าใหม่หลังการแก้ไข (JSON format)';

-- ============================================================================
-- Table: password_reset_requests
-- Description: คำขอ reset password
-- ============================================================================
CREATE TABLE password_reset_requests (
    id BIGINT NOT NULL,
    user_id BIGINT NOT NULL,
    token VARCHAR(256) UNIQUE NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    used_at TIMESTAMPTZ,
    ip_address VARCHAR(45),
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_password_reset_requests PRIMARY KEY (id),
    CONSTRAINT fk_password_reset_requests_user FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

-- Indexes
CREATE INDEX idx_password_reset_requests_user_id ON password_reset_requests(user_id);
CREATE INDEX idx_password_reset_requests_token ON password_reset_requests(token);
CREATE INDEX idx_password_reset_requests_expires_at ON password_reset_requests(expires_at);

-- Comments
COMMENT ON TABLE password_reset_requests IS 'Password Reset Requests - คำขอ reset password';
COMMENT ON COLUMN password_reset_requests.used_at IS 'เวลาที่ใช้ token (NULL = ยังไม่ได้ใช้)';

-- ============================================================================
-- Table: email_verification_requests
-- Description: คำขอยืนยันอีเมล์
-- ============================================================================
CREATE TABLE email_verification_requests (
    id BIGINT NOT NULL,
    user_id BIGINT NOT NULL,
    token VARCHAR(256) UNIQUE NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    verified_at TIMESTAMPTZ,
    ip_address VARCHAR(45),
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_email_verification_requests PRIMARY KEY (id),
    CONSTRAINT fk_email_verification_requests_user FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

-- Indexes
CREATE INDEX idx_email_verification_requests_user_id ON email_verification_requests(user_id);
CREATE INDEX idx_email_verification_requests_token ON email_verification_requests(token);
CREATE INDEX idx_email_verification_requests_expires_at ON email_verification_requests(expires_at);

-- Comments
COMMENT ON TABLE email_verification_requests IS 'Email Verification Requests - คำขอยืนยันอีเมล์';
COMMENT ON COLUMN email_verification_requests.verified_at IS 'เวลาที่ยืนยันอีเมล์ (NULL = ยังไม่ได้ยืนยัน)';
