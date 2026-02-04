# Database Scripts

This directory contains helper scripts for database operations.

## Prerequisites

1. Copy `.env.example` to `.env` in the project root
2. Fill in your database credentials in `.env`
3. Ensure PostgreSQL client (`psql`) is installed

## Scripts

### `run-migration.sh`

Run a single SQL migration file.

**Usage:**
```bash
./scripts/run-migration.sh <path-to-sql-file>
```

**Example:**
```bash
./scripts/run-migration.sh dbscript/PCF-005-030000_0001-01-ddl-01.sql
```

### `run-all-supplier-migrations.sh`

Run all Supplier Management migration files in the correct order.

**Usage:**
```bash
./scripts/run-all-supplier-migrations.sh
```

**What it does:**
1. Creates `supplier_products` table
2. Enhances `supplier` table with additional columns
3. Creates database views and functions
4. Creates database triggers
5. Inserts permissions and key configuration

## Security Notes

- `.env` file is excluded from git via `.gitignore`
- Never commit database passwords to version control
- Use `.env.example` as a template for new developers
- Database password is only stored locally in `.env`

## Troubleshooting

### Permission Denied
```bash
chmod +x scripts/*.sh
```

### .env file not found
```bash
cp .env.example .env
# Edit .env and fill in your credentials
```

### Connection refused
- Ensure PostgreSQL is running
- Check `DB_HOST` and `DB_PORT` in `.env`
- Verify network connectivity

### Authentication failed
- Double-check `DB_USER` and `DB_PASSWORD` in `.env`
- Ensure user has proper permissions on the database
