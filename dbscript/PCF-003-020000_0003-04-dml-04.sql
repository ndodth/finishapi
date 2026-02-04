-- =============================================
-- Script: PCF-003-020000_0003-04-dml-04.sql
-- Description: Update key_config reset from monthly to daily for auth tables
-- Created: 2025-10-20
-- Purpose: Change reset_by from 'month' to 'day' and update key_format to include {DAY}
-- =============================================

-- Update audit_logs key configuration
-- Change from: AUD-202504-00001 (monthly) to AUD-20250414-00001 (daily)
UPDATE key_config
SET
    key_format = '{PREFIX}{SEPARATOR}{YEAR}{MONTH}{DAY}{SEPARATOR}{RUNNO}',
    reset_by = 'day',
    updated_at = NOW()
WHERE key_table = 'audit_logs';

-- Update login_history key configuration
-- Change from: LOG-202504-00001 (monthly) to LOG-20250414-00001 (daily)
UPDATE key_config
SET
    key_format = '{PREFIX}{SEPARATOR}{YEAR}{MONTH}{DAY}{SEPARATOR}{RUNNO}',
    reset_by = 'day',
    updated_at = NOW()
WHERE key_table = 'login_history';

-- Update refresh_tokens key configuration
-- Change from: RTK-202504-00001 (monthly) to RTK-20250414-00001 (daily)
UPDATE key_config
SET
    key_format = '{PREFIX}{SEPARATOR}{YEAR}{MONTH}{DAY}{SEPARATOR}{RUNNO}',
    reset_by = 'day',
    updated_at = NOW()
WHERE key_table = 'refresh_tokens';

-- Confirmation message
DO $$
BEGIN
    RAISE NOTICE 'Successfully updated key_config reset_by from "month" to "day" for 3 tables:';
    RAISE NOTICE '  - audit_logs: AUD-20250414-00001 (daily reset)';
    RAISE NOTICE '  - login_history: LOG-20250414-00001 (daily reset)';
    RAISE NOTICE '  - refresh_tokens: RTK-20250414-00001 (daily reset)';
END $$;
