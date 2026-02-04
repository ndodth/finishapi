-- ============================================================================
-- Script: PCF-007-020000_0005-01-ddl-01.sql
-- Description: Add theme_preference column to users table
-- Version: 007
-- Component: 020000_0005 (User Preferences)
-- Type: DDL (Data Definition Language)
-- Sequence: 01
-- ============================================================================

-- ============================================================================
-- ALTER TABLE: users
-- Description: เพิ่มคอลัมน์ theme_preference สำหรับเก็บค่า theme ที่ผู้ใช้เลือก
-- ============================================================================

-- Add theme_preference column
ALTER TABLE users
ADD COLUMN theme_preference VARCHAR(32) DEFAULT 'gojo';

-- Add index for theme_preference
CREATE INDEX idx_users_theme_preference ON users(theme_preference);

-- Add check constraint to ensure valid theme values
ALTER TABLE users
ADD CONSTRAINT chk_users_theme_preference
CHECK (theme_preference IN ('gojo', 'natural', 'earth', 'ocean'));

-- Comments
COMMENT ON COLUMN users.theme_preference IS 'Theme ที่ผู้ใช้เลือก (gojo|natural|earth|ocean) - default: gojo';

-- ============================================================================
-- End of Script
-- ============================================================================
