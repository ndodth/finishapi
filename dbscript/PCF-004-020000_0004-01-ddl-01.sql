-- ============================================================================
-- Script: PCF-004-020000_0004-01-ddl-01.sql
-- Description: Update refresh_tokens comments to reflect hashing
-- Version: 004
-- Component: 020000_0004 (Authentication Module - Security Enhancement)
-- Type: DDL (Data Definition Language)
-- Sequence: 01
-- Date: 2025-10-14
-- ============================================================================

\echo 'Updating refresh_tokens table comments to reflect token hashing...'

-- Update table and column comments to reflect hashing implementation
COMMENT ON TABLE refresh_tokens IS 'JWT Refresh Tokens - ใช้ในการสร้าง access token ใหม่ (tokens are hashed with SHA256 before storage)';
COMMENT ON COLUMN refresh_tokens.token IS 'Hashed refresh token (SHA256, 44 characters Base64) - NEVER stores plain text for security';
COMMENT ON COLUMN refresh_tokens.replaced_by_token IS 'Hashed token ใหม่ที่แทนที่ token นี้ (token rotation) - also SHA256 hashed';

\echo 'Security enhancement: Refresh tokens are now hashed with SHA256 before storage'
\echo 'This prevents token theft if database is compromised'
\echo ''
\echo 'Implementation notes:'
\echo '  - Client receives plain text token (88 characters Base64)'
\echo '  - Server hashes with SHA256 before storing (44 characters Base64)'
\echo '  - Verification: hash incoming token and compare with stored hash'
\echo '  - Uses constant-time comparison to prevent timing attacks'
\echo ''
\echo 'Comments updated successfully!'
