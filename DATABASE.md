# Database Configuration

This document provides comprehensive database setup and configuration instructions for ProcureFresh.

## Table of Contents
- [PostgreSQL Setup](#postgresql-setup)
- [Connection Details](#connection-details)
- [Docker Compose Setup](#docker-compose-setup)
- [Manual PostgreSQL Setup](#manual-postgresql-setup)
- [Database Initialization](#database-initialization)
- [Entity Framework Migrations](#entity-framework-migrations)
- [Health Check Integration](#health-check-integration)
- [Key Generation System](#key-generation-system)
- [Database Maintenance](#database-maintenance)
- [Troubleshooting](#troubleshooting)

## PostgreSQL Setup

ProcureFresh uses PostgreSQL as its primary database. The recommended setup uses Docker Compose for local development.

### Quick Start

```bash
# Start PostgreSQL using Docker Compose
docker-compose -f docker-compose.dev.yml up -d

# Verify PostgreSQL is running
docker-compose -f docker-compose.dev.yml ps

# View logs
docker-compose -f docker-compose.dev.yml logs -f postgres
```

## Connection Details

### Development Environment

| Parameter | Value |
|-----------|-------|
| Host | `localhost` |
| Port | `5432` |
| Database | `pcfdb` |
| Username | `pcfapp` |
| Password | `Pa$$w0rd.PCF` (configurable in docker-compose.dev.yml) |

### Connection Strings

#### .NET (appsettings.Development.json)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=pcfdb;Username=pcfapp;Password=Pa$$w0rd.PCF"
  }
}
```

#### Flutter (.env)
```bash
# Database connection (if using direct connection)
DB_HOST=localhost
DB_PORT=5432
DB_NAME=pcfdb
DB_USER=pcfapp
DB_PASSWORD=Pa$$w0rd.PCF

# Note: Mobile app typically connects via API, not directly to database
```

#### Next.js (.env.local)
```bash
# Next.js apps connect via API, not directly to database
# Database connection is handled by backend
```

## Docker Compose Setup

### docker-compose.dev.yml

Create or verify the following configuration:

```yaml
version: '3.8'

services:
  postgres:
    image: postgres:16-alpine
    container_name: pcf-postgres
    environment:
      POSTGRES_DB: pcfdb
      POSTGRES_USER: pcfapp
      POSTGRES_PASSWORD: Pa$$w0rd.PCF
      PGDATA: /var/lib/postgresql/data/pgdata
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
      - ./dbscript:/docker-entrypoint-initdb.d:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U pcfapp -d pcfdb"]
      interval: 10s
      timeout: 5s
      retries: 5
    restart: unless-stopped

volumes:
  postgres_data:
    name: pcf-postgres-data
```

### Docker Commands

```bash
# Start services
docker-compose -f docker-compose.dev.yml up -d

# Stop services
docker-compose -f docker-compose.dev.yml down

# Stop and remove volumes (WARNING: deletes all data)
docker-compose -f docker-compose.dev.yml down -v

# Restart PostgreSQL
docker-compose -f docker-compose.dev.yml restart postgres

# View logs
docker-compose -f docker-compose.dev.yml logs -f postgres

# Execute SQL commands
docker-compose -f docker-compose.dev.yml exec postgres psql -U pcfapp -d pcfdb

# Backup database
docker-compose -f docker-compose.dev.yml exec postgres pg_dump -U pcfapp pcfdb > backup.sql

# Restore database
docker-compose -f docker-compose.dev.yml exec -T postgres psql -U pcfapp -d pcfdb < backup.sql
```

## Manual PostgreSQL Setup

If you prefer to install PostgreSQL locally instead of using Docker:

### macOS (using Homebrew)

```bash
# Install PostgreSQL
brew install postgresql@16

# Start PostgreSQL service
brew services start postgresql@16

# Create user and database
psql postgres
```

```sql
CREATE USER pcfapp WITH PASSWORD 'Pa$$w0rd.PCF';
CREATE DATABASE pcfdb OWNER pcfapp;
GRANT ALL PRIVILEGES ON DATABASE pcfdb TO pcfapp;
\q
```

### Ubuntu/Debian

```bash
# Install PostgreSQL
sudo apt update
sudo apt install postgresql-16

# Start PostgreSQL service
sudo systemctl start postgresql
sudo systemctl enable postgresql

# Create user and database
sudo -u postgres psql
```

```sql
CREATE USER pcfapp WITH PASSWORD 'Pa$$w0rd.PCF';
CREATE DATABASE pcfdb OWNER pcfapp;
GRANT ALL PRIVILEGES ON DATABASE pcfdb TO pcfapp;
\q
```

### Windows

1. Download PostgreSQL installer from https://www.postgresql.org/download/windows/
2. Run installer and follow installation wizard
3. Use pgAdmin or psql to create user and database:

```sql
CREATE USER pcfapp WITH PASSWORD 'Pa$$w0rd.PCF';
CREATE DATABASE pcfdb OWNER pcfapp;
GRANT ALL PRIVILEGES ON DATABASE pcfdb TO pcfapp;
```

## Database Initialization

### Using Entity Framework Migrations

The recommended approach is to use Entity Framework Core migrations:

```bash
# Navigate to backend API project
cd backend/PCF.API

# Apply all pending migrations
dotnet ef database update

# Apply specific migration
dotnet ef database update <MigrationName>

# Revert to previous migration
dotnet ef database update <PreviousMigrationName>

# Reset database (WARNING: deletes all data)
dotnet ef database drop
dotnet ef database update
```

### Using SQL Scripts

Alternatively, execute SQL scripts from the `dbscript/` directory:

```bash
# Execute all scripts in order (from project root)
for file in dbscript/*.sql; do
  docker-compose -f docker-compose.dev.yml exec -T postgres psql -U pcfapp -d pcfdb < "$file"
done

# Execute specific script
docker-compose -f docker-compose.dev.yml exec -T postgres psql -U pcfapp -d pcfdb < dbscript/PCF-001-010000_0001-01-ddl-01.sql
```

### Initial Data Setup

After creating tables, populate initial data:

```bash
# Execute DML scripts
cd backend/PCF.API

# Run seed data (if implemented)
dotnet run --seed-data

# Or execute SQL directly
PGPASSWORD='Pa$$w0rd.PCF' psql -h localhost -U pcfapp -d pcfdb -c "INSERT INTO roles (...) VALUES (...);"
```

## Entity Framework Migrations

### Creating Migrations

```bash
cd backend/PCF.API

# Create new migration
dotnet ef migrations add MigrationName

# Create migration with specific context
dotnet ef migrations add MigrationName --context ProcureFreshDbContext

# Create migration with output directory
dotnet ef migrations add MigrationName --output-dir Infrastructure/Persistence/Migrations
```

### Applying Migrations

```bash
# Apply all pending migrations
dotnet ef database update

# Apply to specific migration (upgrade or downgrade)
dotnet ef database update MigrationName

# Generate SQL script (without applying)
dotnet ef migrations script

# Generate SQL script for specific migration range
dotnet ef migrations script FromMigration ToMigration
```

### Managing Migrations

```bash
# List all migrations
dotnet ef migrations list

# Remove last migration (if not applied)
dotnet ef migrations remove

# View migration details
dotnet ef migrations script --idempotent
```

### Migration Best Practices

1. **Always review migration code** before applying
2. **Test migrations** on development database first
3. **Generate SQL scripts** for production deployments
4. **Never modify applied migrations** - create new ones instead
5. **Keep migrations small** - one logical change per migration
6. **Document breaking changes** in migration comments

## Health Check Integration

ProcureFresh includes comprehensive health checks for database connectivity.

### Backend Health Endpoint

The backend exposes `/healthstatus` endpoint that checks:
- Database connectivity
- Database response time
- Table accessibility
- Connection pool status

```bash
# Check backend and database health
curl http://localhost:5101/healthstatus
```

### Expected Response

```json
{
  "status": "healthy",
  "timestamp": "2025-10-20T10:30:00Z",
  "backend": {
    "status": "healthy",
    "responseTime": 5
  },
  "database": {
    "status": "healthy",
    "responseTime": 12,
    "connected": true
  }
}
```

### Mobile App Integration

The mobile app automatically monitors backend health:
- Real-time backend status monitoring
- Database connectivity verification
- Response time measurements
- Localized error messages (Thai/English)
- Automatic retry mechanisms
- Network connectivity validation

## Key Generation System

ProcureFresh implements a sophisticated multi-table key generation system for generating custom primary keys with various formats and running numbers.

### Overview

The system supports:
- **Custom Key Formats**: Define key patterns with placeholders (PREFIX, YEAR, MONTH, WEEK, DAY, RUNNO, SUFFIX)
- **Automatic Reset**: Running numbers can reset daily, weekly, monthly, yearly, or never
- **Parent-Child Relationships**: Generate child keys based on parent IDs with tracking
- **Flexible Configuration**: Table-specific configurations stored in database
- **Thread-Safe**: PostgreSQL functions ensure proper locking and concurrent access

### Core Components

The key generation system consists of four tables:

1. **key_config** - Configures key format per table
2. **key_generated** - Tracks running numbers
3. **key_parent_tracker** - Manages parent-child running numbers
4. **key_config_child** - Configures parent-child relationships

### Table: key_config

Defines the key format and reset period for each table.

**Schema:**
```sql
CREATE TABLE key_config (
	key_table text NOT NULL,                        -- Table name (e.g., 'users', 'orders')
	key_column text DEFAULT 'id'::text NOT NULL,
	key_table_column_fk text NULL,
	prefix_table text NULL, 
	prefix_column text NULL,
	prefix_column_ref text NULL,
	prefix varchar(32) NOT NULL,                    -- Prefix key
	suffix varchar(32) NULL,                        -- Optional fixed suffix
	separator varchar(8) NULL,                      -- Separator character (e.g., '-')
	key_format text NULL,                           -- Format pattern with placeholders
	run_size int4 NOT NULL,                         -- Padding length for RUNNO (e.g., 4 = 0001)
	reset_by varchar(8) NULL,                       -- 'year', 'month', 'week', 'day', 'none'
	active bool DEFAULT true NULL,
	created_at timestamptz DEFAULT CURRENT_TIMESTAMP NULL,
	updated_at timestamptz DEFAULT CURRENT_TIMESTAMP NULL,
	CONSTRAINT key_config_ck_01 CHECK (((reset_by)::text = ANY (ARRAY[('year'::character varying)::text, ('month'::character varying)::text, ('week'::character varying)::text, ('day'::character varying)::text, ('none'::character varying)::text]))),
	CONSTRAINT key_config_pk PRIMARY KEY (key_table)
);

-- Table Triggers

create trigger trg_set_key_table after
insert or delete or update on
    public.key_config for each row execute function create_trg_set_table_key();
```

**Example Configuration:**
```sql
-- User IDs: USR-2025100001
INSERT INTO key_config (key_table, prefix, separator, run_size, reset_by)
VALUES ('users', 'USR', '-', 4, 'month');

-- Order IDs: ORD-20251020-0001
INSERT INTO key_config (key_table, key_format, prefix, separator, run_size, reset_by)
VALUES ('orders', '{PREFIX}-{YEAR}{MONTH}{DAY}-{RUNNO}', 'ORD', '-', 4, 'day');

-- Product IDs: PRD-0001 (never reset)
INSERT INTO key_config (key_table, prefix, separator, run_size, reset_by)
VALUES ('products', 'PRD', '-', 4, 'none');
```

**Format Placeholders:**
- `{PREFIX}` - Fixed prefix from key_prefix column
- `{SUFFIX}` - Fixed suffix from key_suffix column
- `{SEPARATOR}` - Separator character
- `{YEAR}` - Current year (4 digits, e.g., 2025)
- `{MONTH}` - Current month (2 digits, e.g., 10)
- `{WEEK}` - Current week (2 digits, e.g., 42)
- `{DAY}` - Current day (2 digits, e.g., 20)
- `{RUNNO}` - Running number with padding
- `{FK}` - Foreign key value (for parent-child relationships)

### Table: key_generated

Tracks running numbers for each table/prefix combination.

**Schema:**
```sql
CREATE TABLE key_generated (
	key_table text NOT NULL,                      -- Table name
	key_prefix text NOT NULL,                     -- Prefix used for grouping
	on_year int4 NULL,                            -- Year for reset tracking
	on_month int4 NULL,                           -- Month for reset tracking
	on_week int4 NULL,                            -- Week for reset tracking
	on_day int4 NULL,                             -- Day for reset tracking
	last_runno int8 DEFAULT 0 NOT NULL,           -- Current running number
	last_key text NULL,                           -- Current primary key
	created_at timestamptz DEFAULT CURRENT_TIMESTAMP NULL,
	updated_at timestamptz DEFAULT CURRENT_TIMESTAMP NULL,
	CONSTRAINT key_generated_pk PRIMARY KEY (key_table, key_prefix)
);

```

**Example Data:**
```sql
-- User running numbers for October 2025
INSERT INTO key_generated (key_table, key_prefix, reset_year, reset_month, last_runno)
VALUES ('users', 'USR', 2025, 10, 5);

-- Order running numbers for today
INSERT INTO key_generated (key_table, key_prefix, reset_year, reset_month, reset_day, last_runno)
VALUES ('orders', 'ORD', 2025, 10, 20, 23);
```

### Table: key_parent_tracker

Manages running numbers for parent-child relationships.

**Schema:**
```sql
CREATE TABLE key_parent_tracker (
	parent_table text NOT NULL,                     -- Parent table name
	parent_id text NOT NULL,                        -- Parent record ID
	last_runno int8 DEFAULT 0 NOT NULL,             -- Running number for children
	last_key text NULL,                             -- Current primary key for children
	created_at timestamptz DEFAULT CURRENT_TIMESTAMP NULL,
	updated_at timestamptz DEFAULT CURRENT_TIMESTAMP NULL,
	CONSTRAINT key_parent_tracker_pk PRIMARY KEY (parent_table, parent_id)
);
```

**Example Usage:**
```sql
-- Order ORD-20251020-0001 has 3 order lines
INSERT INTO key_parent_tracker (parent_table, parent_id)
VALUES ('sales_orders', 'ORD-20251020-0001');

-- Next order line will be: ORD-20251020-0001-004
```

### Table: key_config_child

Configures parent-child key generation rules.

**Schema:**
```sql
CREATE TABLE key_config_child (
	parent_table text NOT NULL,                     -- Parent table name
	child_table text NOT NULL,                      -- Child table name
	parent_key_column text NOT NULL,                -- Parent key column name
	child_key_column text NOT NULL,                 -- Child key column name
	child_parent_key_column text NOT NULL,          -- Child column name fk to parent key
	runno_size int4 DEFAULT 3 NULL,                 -- Padding length for child RUNNO
	separator varchar(8) DEFAULT '-'::character varying NULL,
	status_column varchar(64) NULL,                 -- Parent statuses column name
	allowed_statuses _text NULL,                    -- Parent statuses that allow new children
	cleanup_statuses _text NULL,                    -- Statuses that trigger cleanup
	active bool DEFAULT true NULL,
	created_at timestamptz DEFAULT CURRENT_TIMESTAMP NULL,
	updated_at timestamptz DEFAULT CURRENT_TIMESTAMP NULL,
	CONSTRAINT key_config_child_pk PRIMARY KEY (parent_table, child_table)
);

-- Table Triggers

create trigger trg_set_parent_child_table after
insert or delete or update on
    public.key_config_child for each row execute function create_trg_parent_child();
```

**Example Configuration:**
```sql
-- Order lines: use parent order ID + running number
INSERT INTO key_config_child
(parent_table, child_table, parent_key_column, child_key_column, child_parent_key_column, runno_size, separator, status_column,
 allowed_statuses, cleanup_statuses)
VALUES
('sales_order', 'sales_order_line', 'id', 'id', 'order_id', 4, '-', 'status',
 ARRAY['DRAFT', 'CONFIRMED']::VARCHAR[], ARRAY['CANCELLED', 'CLOSED']::VARCHAR[]);

-- Result: ORD-20251020-0001-0001, ORD-20251020-0001-0002, etc.

-- Supplier products: use parent supplier ID + running number
INSERT INTO key_config_child
(parent_table, child_table, parent_key_column, child_key_column, child_parent_key_column, runno_size, separator, active)
VALUES
('supplier', 'supplier_products', 'id', 'id', 'supplier_id', 4, '-', true);

-- Result: SUP-000001-0001, SUP-000001-0002, SUP-000002-0001, etc.
```

### PostgreSQL Function: generate_key()

The main function for generating keys.

**Function Signature:**
```sql
CREATE OR REPLACE FUNCTION generate_key_id() RETURNS trigger
```

**Usage Examples:**

```sql
-- Generate user ID
create trigger trg_set_users_key before
insert on
    public.users for each row execute function generate_key_id()
-- Result: USR-2025100001

-- Generate order ID
create trigger trg_set_sales_orders_key before
insert on
    public.sales_orders for each row execute function generate_key_id()
-- Result: ORD-20251020-0001

-- Generate order line ID (with parent)
create trigger trg_generate_sales_order_lines_id before
insert on
    public.sales_order_lines for each row execute function generate_child_id()
-- Result: ORD-20251020-0001-001
```

### Standard Pattern for PK Generation

When creating new tables with auto-generated primary keys, follow these standard patterns:

#### Pattern 1: Independent Tables (Parent Tables)

For tables that are **NOT** child tables in a parent-child relationship:

**Steps:**
1. **Create table** with `id VARCHAR(64)` as primary key
2. **Add to `key_config`** with appropriate configuration
3. **Database triggers automatically created** by `key_config` trigger

**Example: Supplier Table**
```sql
-- Step 1: Table structure (in DDL script)
CREATE TABLE supplier (
    id VARCHAR(64) NOT NULL,
    code VARCHAR(64) NOT NULL,
    name VARCHAR(256) NOT NULL,
    active BOOLEAN DEFAULT true,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT supplier_pk PRIMARY KEY (id)
);

-- Step 2: Key configuration (in DML script)
INSERT INTO key_config (
    key_table,
    key_column,
    prefix,
    separator,
    run_size,
    reset_by,
    active
) VALUES (
    'supplier',      -- Table name
    'id',            -- PK column name
    'SUP',           -- Prefix (2-4 characters)
    '-',             -- Separator
    6,               -- Running number length (6 = 000001)
    'none',          -- Reset period: 'year', 'month', 'week', 'day', 'none'
    true
);

-- Step 3: Triggers created automatically by key_config trigger
-- No manual trigger creation needed!
```

**Result:** `SUP-000001`, `SUP-000002`, `SUP-000003`, ...

#### Pattern 2: Child Tables (Parent-Child Relationship)

For tables that **ARE** child tables with parent-child relationship:

**Steps:**
1. **Create table** with `id VARCHAR(64)` as primary key
2. **Include foreign key** to parent table (e.g., `supplier_id`)
3. **Add to `key_config_child`** (NOT `key_config`)
4. **Database triggers automatically created** by `key_config_child` trigger

**Example: Supplier Products Table**
```sql
-- Step 1: Table structure (in DDL script)
CREATE TABLE supplier_products (
    id VARCHAR(64) NOT NULL,
    supplier_id VARCHAR(64) NOT NULL,  -- FK to parent
    product_id VARCHAR(64) NOT NULL,
    unit_price NUMERIC(18,4),
    active BOOLEAN DEFAULT true,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT supplier_products_pk PRIMARY KEY (id),
    CONSTRAINT supplier_products_supplier_fk FOREIGN KEY (supplier_id)
        REFERENCES supplier(id) ON DELETE CASCADE
);

-- Step 2: Child key configuration (in DML script)
INSERT INTO key_config_child (
    parent_table,
    child_table,
    parent_key_column,
    child_key_column,
    child_parent_key_column,
    runno_size,
    separator,
    active
) VALUES (
    'supplier',           -- Parent table name
    'supplier_products',  -- Child table name
    'id',                 -- Parent PK column
    'id',                 -- Child PK column
    'supplier_id',        -- Child FK column to parent
    4,                    -- Running number length (4 = 0001)
    '-',                  -- Separator
    true
);

-- Step 3: Triggers created automatically by key_config_child trigger
-- No manual trigger creation needed!
```

**Result:** `SUP-000001-0001`, `SUP-000001-0002`, `SUP-000002-0001`, ...

#### Important Rules

**✅ DO:**
- Use `key_config` for independent/parent tables
- Use `key_config_child` for child tables in parent-child relationships
- Let database triggers handle ID generation (auto-created from config)
- Use `run_size` = 4-6 for most tables (balances readability and capacity)
- Use `reset_by = 'none'` unless you have specific business requirements

**❌ DON'T:**
- Create manual triggers for ID generation (triggers auto-created from config)
- Mix `key_config` and `key_config_child` for the same table
- Use `key_config` for child tables (use `key_config_child` instead)
- Manually insert IDs in application code (let database handle it)

#### Timestamp Triggers

For `updated_at` columns, use the existing `set_updated_at()` function:

```sql
-- Update timestamp trigger (for any table)
CREATE TRIGGER trigger_update_tablename_timestamp
    BEFORE UPDATE ON tablename
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();
```

This is **separate from ID generation** and must be created manually in trigger scripts.

### Entity Framework Configuration

#### Composite Primary Key Configuration

For tables with composite primary keys like `key_generated`:

```csharp
public class KeyGenerated : BaseTimestampEntity
{
    [Column("key_table")]
    [MaxLength(64)]
    public string KeyTable { get; set; }  = null!;

    [Column("key_prefix")]
    public string KeyPrefix { get; set; }  = null!;

    [Column("on_year")]
    public int? OnYear { get; set; }

    [Column("on_month")]
    public int? OnMonth { get; set; }

    [Column("on_week")]
    public int? OnWeek { get; set; }

    [Column("on_day")]
    public int? OnDay { get; set; }

    [Column("last_runno")]
    public long LastRunno { get; set; }

    [Column("last_key")]
    public string? LastKey { get; set; }
}

// In DbContext configuration
modelBuilder.Entity<KeyGenerated>()
    .HasKey(k => new { k.KeyTable, k.KeyPrefix });

```

#### PostgreSQL Array Type Configuration

For tables using PostgreSQL arrays like `key_config_child`:

```csharp
public class KeyConfigChild : BaseAuditableEntity
{
    [Column("parent_table")]
    [MaxLength(64)]
    public string ParentTable { get; set; } = null!;

    [Column("child_table")]
    [MaxLength(64)]
    public string ChildTable { get; set; } = null!;

    [Column("parent_key_column")]
    [MaxLength(64)]
    public string ParentKeyColumn { get; set; }  = null!;

    [Column("child_key_column")]
    [MaxLength(64)]
    public string ChildKeyColumn { get; set; }  = null!;

    [Column("child_parent_key_column")]
    [MaxLength(64)]
    public string ChildParentKeyColumn { get; set; }  = null!;

    [Column("runno_size")]
    public int RunnoSize { get; set; }

    [Column("separator")]
    [MaxLength(8)]
    public string? Separator { get; set; }
  
    [Column("status_column")]
    [MaxLength(64)]
    public string? StatusColumn { get; set; }

    [Column("allowed_statuses")]
    public string[]? AllowedStatuses { get; set; }

    [Column("cleanup_statuses")]
    public string[]? CleanupStatuses { get; set; }

}

// In DbContext configuration
modelBuilder.Entity<KeyConfigChild>()
    .HasKey(k => new { k.ParentTable, k.ChildTable });

modelBuilder.Entity<KeyConfigChild>()
    .Property(k => k.AllowedStatuses)
    .HasColumnType("varchar(32)[]");

modelBuilder.Entity<KeyConfigChild>()
    .Property(k => k.CleanupStatuses)
    .HasColumnType("varchar(32)[]");
```

### 🚨 CRITICAL: Entity Property Initialization

When working with auto-generated keys in Entity Framework:

**ALWAYS use `= null!` for ID fields:**
```csharp
public class User
{
    [Column("id")]
    [MaxLength(64)]
    public string Id { get; set; } = null!;  // ✅ CORRECT
}
```

**NEVER use `= string.Empty`:**
```csharp
public class User
{
    public string Id { get; set; } = string.Empty;  // ❌ WRONG - Causes FK violations
}
```

**Why?**
- `= null!` tells EF Core: "Database will provide this value, exclude from INSERT"
- `= string.Empty` tells EF Core: "Include this field in INSERT with empty string value"
- With trigger-generated IDs, using `string.Empty` causes FK constraints to fail

**EF Core Configuration:**
```csharp
modelBuilder.Entity<User>()
    .Property(u => u.Id)
    .ValueGeneratedOnAdd()
    .Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
```

> 📘 **See**: [TROUBLESHOOTING_FK_CONSTRAINT.md](TROUBLESHOOTING_FK_CONSTRAINT.md) for detailed troubleshooting

### Reset Periods

The system supports different reset periods for running numbers:

| Period | Description | Example |
|--------|-------------|---------|
| `none` | Never reset, increments forever | PRD-0001, PRD-0002, PRD-0003... |
| `year` | Reset on January 1st | USR-20250001, USR-20250002... → USR-20260001 |
| `month` | Reset on 1st of each month | ORD-2025010001, ORD-2025010002... → ORD-2025020001 |
| `week` | Reset each Monday | WK-202501-001... → WK-202502-001 |
| `day` | Reset daily | DLV-20251020-001... → DLV-20251021-001 |

### Common Key Patterns

```sql
-- Simple sequential: PRD-0001, PRD-0002, ...
key_format: '{PREFIX}-{RUNNO}'
reset_period: 'none'

-- Year-Month-Sequence: USR-2025100001, USR-2025100002, ...
key_format: '{PREFIX}-{YEAR}{MONTH}{RUNNO}'
reset_period: 'month'

-- Date-based: ORD-20251020-0001, ORD-20251020-0002, ...
key_format: '{PREFIX}-{YEAR}{MONTH}{DAY}-{RUNNO}'
reset_period: 'day'

-- Parent-Child: ORD-20251020-0001-001 (order line)
key_format: '{FK}{SEPARATOR}{RUNNO}'
(configured in key_config_child)

-- With suffix: EMP-202510-0001E, EMP-202510-0002E, ...
key_format: '{PREFIX}-{YEAR}{MONTH}-{RUNNO}{SUFFIX}'
key_suffix: 'E'
```

### Best Practices

1. **Configure before first insert**: Set up key_config before inserting records
2. **Use appropriate reset periods**: Daily for transactional data, monthly for master data
3. **Consistent formats**: Use same format for related tables
4. **Adequate padding**: Use running_length 4-6 for most tables
5. **Monitor running numbers**: Set up alerts when approaching limits
6. **Test parent-child**: Verify child key generation in all parent statuses

### Troubleshooting

#### Key not generating
```sql
-- Check if config exists
SELECT * FROM key_config WHERE key_table = 'your_table';

-- Check if trigger exists
SELECT tgname FROM pg_trigger WHERE tgrelid = 'your_table'::regclass;

-- Manually test key generation
SELECT generate_key('your_table');
```

#### Running number not incrementing
```sql
-- Check current running number
SELECT * FROM key_generated WHERE key_table = 'your_table';

-- Manually increment if needed
UPDATE key_generated
SET running_number = running_number + 1
WHERE key_table = 'your_table' AND key_prefix = 'YOUR';
```

#### Reset not happening
```sql
-- Check reset_period configuration
SELECT key_table, reset_period FROM key_config WHERE key_table = 'your_table';

-- Check current reset values
SELECT * FROM key_generated WHERE key_table = 'your_table';
```

## Database Maintenance

### Regular Maintenance Tasks

#### Vacuum and Analyze

```sql
-- Vacuum all tables
VACUUM ANALYZE;

-- Vacuum specific table
VACUUM ANALYZE users;

-- Full vacuum (requires exclusive lock)
VACUUM FULL;
```

#### Update Statistics

```sql
-- Update statistics for query planner
ANALYZE;

-- Update statistics for specific table
ANALYZE products;
```

#### Reindex

```sql
-- Reindex all tables
REINDEX DATABASE pcfdb;

-- Reindex specific table
REINDEX TABLE users;

-- Reindex specific index
REINDEX INDEX idx_users_email;
```

### Monitoring Queries

#### Check Database Size

```sql
SELECT
    pg_database.datname,
    pg_size_pretty(pg_database_size(pg_database.datname)) AS size
FROM pg_database
WHERE datname = 'pcfdb';
```

#### Check Table Sizes

```sql
SELECT
    schemaname,
    tablename,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename)) AS size,
    pg_size_pretty(pg_relation_size(schemaname||'.'||tablename)) AS table_size,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename) - pg_relation_size(schemaname||'.'||tablename)) AS indexes_size
FROM pg_tables
WHERE schemaname = 'public'
ORDER BY pg_total_relation_size(schemaname||'.'||tablename) DESC;
```

#### Check Active Connections

```sql
SELECT
    pid,
    usename,
    application_name,
    client_addr,
    state,
    query_start,
    query
FROM pg_stat_activity
WHERE datname = 'pcfdb';
```

#### Kill Long-Running Queries

```sql
-- Identify long-running queries
SELECT
    pid,
    now() - query_start AS duration,
    query
FROM pg_stat_activity
WHERE state = 'active'
  AND now() - query_start > interval '5 minutes';

-- Kill specific query
SELECT pg_terminate_backend(<pid>);
```

### Backup and Restore

#### Automated Backups

```bash
# Backup script
#!/bin/bash
BACKUP_DIR="/backups"
TIMESTAMP=$(date +%Y%m%d_%H%M%S)
docker-compose -f docker-compose.dev.yml exec -T postgres pg_dump -U pcfapp pcfdb | gzip > "$BACKUP_DIR/pcfdb_$TIMESTAMP.sql.gz"
```

#### Manual Backup

```bash
# Full database backup
docker-compose -f docker-compose.dev.yml exec postgres pg_dump -U pcfapp pcfdb > backup.sql

# Compressed backup
docker-compose -f docker-compose.dev.yml exec postgres pg_dump -U pcfapp pcfdb | gzip > backup.sql.gz

# Schema only
docker-compose -f docker-compose.dev.yml exec postgres pg_dump -U pcfapp --schema-only pcfdb > schema.sql

# Data only
docker-compose -f docker-compose.dev.yml exec postgres pg_dump -U pcfapp --data-only pcfdb > data.sql
```

#### Restore

```bash
# Restore from backup
docker-compose -f docker-compose.dev.yml exec -T postgres psql -U pcfapp -d pcfdb < backup.sql

# Restore from compressed backup
gunzip -c backup.sql.gz | docker-compose -f docker-compose.dev.yml exec -T postgres psql -U pcfapp -d pcfdb
```

## Troubleshooting

### Connection Issues

#### Cannot connect to database

```bash
# Check if PostgreSQL is running
docker-compose -f docker-compose.dev.yml ps postgres

# Check PostgreSQL logs
docker-compose -f docker-compose.dev.yml logs postgres

# Test connection manually
docker-compose -f docker-compose.dev.yml exec postgres psql -U pcfapp -d pcfdb -c "SELECT 1;"
```

#### Port already in use

```bash
# Find process using port 5432
lsof -i :5432

# Kill the process
kill -9 <PID>

# Or change port in docker-compose.dev.yml
ports:
  - "5433:5432"  # Use 5433 externally instead
```

### Migration Issues

#### Migration pending but not applied

```bash
# View pending migrations
dotnet ef migrations list

# Apply all pending
dotnet ef database update

# If stuck, try resetting
dotnet ef database drop
dotnet ef database update
```

#### Migration conflict

```bash
# Remove last migration (if not applied to other environments)
dotnet ef migrations remove

# If already applied, create compensating migration
dotnet ef migrations add FixConflict
```

### Performance Issues

#### Slow queries

```sql
-- Enable query logging in postgresql.conf
log_min_duration_statement = 1000  # Log queries slower than 1 second

-- Or set for current session
SET log_min_duration_statement = 1000;

-- Check for missing indexes
SELECT
    schemaname,
    tablename,
    attname,
    n_distinct,
    correlation
FROM pg_stats
WHERE schemaname = 'public'
ORDER BY n_distinct DESC;
```

#### High connection count

```sql
-- Check connection limit
SHOW max_connections;

-- Check current connections
SELECT count(*) FROM pg_stat_activity WHERE datname = 'pcfdb';

-- Kill idle connections
SELECT pg_terminate_backend(pid)
FROM pg_stat_activity
WHERE datname = 'pcfdb'
  AND state = 'idle'
  AND state_change < now() - interval '1 hour';
```

### Data Issues

#### Foreign key constraint violations

See [TROUBLESHOOTING_FK_CONSTRAINT.md](TROUBLESHOOTING_FK_CONSTRAINT.md) for detailed troubleshooting of foreign key issues.

Key points:
- NEVER use `= string.Empty` in Entity Framework entities
- ALWAYS use `= null!` for database-generated fields
- NEVER manually set primary key values
- Let database triggers handle ID generation

#### Data corruption

```bash
# Check database integrity
docker-compose -f docker-compose.dev.yml exec postgres psql -U pcfapp -d pcfdb -c "SELECT * FROM pg_database WHERE datname = 'pcfdb';"

# Restore from backup if needed
docker-compose -f docker-compose.dev.yml down
docker volume rm pcf-postgres-data
docker-compose -f docker-compose.dev.yml up -d
# Then restore from backup
```

## Additional Resources

- [CLAUDE.md](CLAUDE.md) - Entity Framework rules and conventions
- [AUTHENTICATION.md](AUTHENTICATION.md) - Authentication database schema and implementation
- [STRUCTURE.md](STRUCTURE.md) - Database script organization
- [DEVELOPMENT.md](DEVELOPMENT.md) - Migration commands and workflows
- [TECHNICAL.md](TECHNICAL.md) - Database architecture details
- [TROUBLESHOOTING_FK_CONSTRAINT.md](TROUBLESHOOTING_FK_CONSTRAINT.md) - Foreign key troubleshooting
- [PostgreSQL Documentation](https://www.postgresql.org/docs/)
- [Entity Framework Core Documentation](https://docs.microsoft.com/en-us/ef/core/)
