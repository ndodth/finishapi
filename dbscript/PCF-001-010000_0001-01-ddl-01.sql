-- --------------------------------------------------------
-- Company:           Syaco Co., Ltd. 
-- Organization:      Syaco DEV@2025
-- Project:	          GOJO-SYC
-- Database Name:     pcfdb
-- Version:           1.0.0
-- Author:            CHKK
-- Date Created:      2025-09-01
-- --------------------------------------------------------

-- Database: pcfdb
CREATE ROLE pcfapp WITH 
	LOGIN
	PASSWORD 'Pa$$w0rd.PCF'
	CREATEDB
	CONNECTION LIMIT -1;
GRANT CREATE ON TABLESPACE pg_default TO pcfapp;

DROP DATABASE IF EXISTS pcfdb;

CREATE DATABASE pcfdb OWNER pcfapp;

--------------------------------------------------------------------------------------------------------------------------------------------------------

-- All below script run on database by query tool.

--------------------------------------------------------------------------------------------------------------------------------------------------------

-- Table base key_config

-- Drop table

DROP TABLE IF EXISTS key_config CASCADE;

CREATE TABLE key_config (
    key_table TEXT NOT NULL,                  -- Table Name e.g. product_branch
    key_column TEXT NOT NULL DEFAULT 'id',    -- Table Column Name e.g. code
    key_table_column_fk TEXT,                 -- Table Column Foreign key e.g. branch_id
    prefix_table TEXT,                        -- Prefix Table Name e.g. branch
    prefix_column TEXT,                       -- Prefix Column Name e.g. code
    prefix_column_ref TEXT,                   -- Prefix Column References Primary Key e.g. id
    prefix VARCHAR(32) NOT NULL,
    suffix VARCHAR(32),
    separator VARCHAR(8),
    key_format TEXT,
    run_size INT4 NOT NULL,                   -- Size of the run number (e.g., 6 for 000001)
    reset_by VARCHAR(8),      -- Reset by can be 'year', 'month', 'week', 'day', 'none' or NULL (no reset)
    active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT key_config_pk PRIMARY KEY (key_table),
    CONSTRAINT key_config_ck_01 CHECK (reset_by IN ('year', 'month', 'week', 'day', 'none'))
);

-- Add Comment for column key_format
COMMENT ON COLUMN key_config.key_format IS
'
Defines the custom key generation format for the specified table.

Supported placeholders:
{PREFIX}    : Prefix value from configuration (e.g., "EMP", "BO").
{FK}        : Foreign key value fetched dynamically (e.g., branch code).
{SEPARATOR} : Separator character (e.g., "-", "/") from configuration.
{YEAR}      : Current year (4 digits).
{MONTH}     : Current month (2 digits, zero-padded).
{WEEK}      : Current ISO week number (2 digits, zero-padded).
{DAY}       : Current day of month (2 digits, zero-padded).
{RUNNO}     : Auto-increment running number (zero-padded based on run_size).
{SUFFIX}    : Suffix value from configuration (optional).

Example: {PREFIX}-{YEAR}{MONTH}-{RUNNO}{SUFFIX} → "EMP-202504-0001E".
';

COMMENT ON TABLE key_config IS
'
Configuration table for dynamic key generation.

Each record defines how to generate a unique key for a specific table, 
including prefix, separator, suffix, running number size, reset period (yearly, monthly, weekly, daily, none), 
foreign key prefix source, and custom key format.
';

---------------------------------------------------------------------------------------------------------------------------

-- Table base key_generated

-- Drop table

DROP TABLE IF EXISTS key_generated CASCADE;

CREATE TABLE key_generated (
    key_table TEXT NOT NULL,
    key_prefix TEXT NOT NULL,
    on_year INT4,
    on_month INT4,
    on_week INT4,
    on_day INT4,
    last_runno INT8 NOT NULL DEFAULT 0,
    last_key TEXT,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT key_generated_pk PRIMARY KEY (key_table, key_prefix)
);

---------------------------------------------------------------------------------------------------------------------------

-- ============================================
-- Generic Parent-Child Primary Key System
-- รองรับหลายๆ ตาราง parent-child
-- ============================================

-- Drop table

DROP TABLE IF EXISTS key_parent_tracker CASCADE;

-- 1. ตารางกลางเก็บ runno สำหรับทุกตาราง
CREATE TABLE key_parent_tracker (
    parent_table TEXT NOT NULL,
    parent_id TEXT NOT NULL,
    last_runno INT8 NOT NULL DEFAULT 0,
    last_key TEXT,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT key_parent_tracker_pk PRIMARY KEY (parent_table, parent_id)
);

-- Drop table

DROP TABLE IF EXISTS key_config_child CASCADE;

-- 2. ตารางเก็บการตั้งค่าสำหรับแต่ละตารางคู่
CREATE TABLE key_config_child (
    parent_table TEXT NOT NULL,
    child_table TEXT NOT NULL,
    parent_key_column TEXT NOT NULL,
    child_key_column TEXT NOT NULL,
    child_parent_key_column TEXT NOT NULL,
    runno_size INT4 DEFAULT 3, -- จำนวนหลัก เช่น 3 หลัก
    separator VARCHAR(8) DEFAULT '-',
    status_column VARCHAR(64), -- column ที่เก็บสถานะใน parent table
    allowed_statuses TEXT[], -- สถานะที่อนุญาตให้เพิ่ม child
    cleanup_statuses TEXT[], -- สถานะที่ต้องลบ runno tracker
    active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT key_config_child_pk PRIMARY KEY (parent_table, child_table)
);
