-- =============================================
-- Script: PCF-003-020000_0003-05-dml-05.sql
-- Description: Update login_sessions run_size from 4 to 5
-- Created: 2025-10-20
-- Purpose: Increase running number size for login_sessions
-- =============================================

-- Update login_sessions key configuration
-- Change run_size from 4 to 5 digits
UPDATE key_config
SET
    run_size = 5,
    updated_at = NOW()
WHERE key_table = 'login_sessions';

-- Confirmation message
DO $$
BEGIN
    RAISE NOTICE 'Successfully updated login_sessions run_size from 4 to 5';
    RAISE NOTICE 'New format: LGS-20251019-00001 (5-digit running number)';
END $$;
