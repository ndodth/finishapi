#!/bin/bash

# Run all Supplier Management migrations in order
# This script executes all SQL files for the supplier management feature

# Set script directory
SCRIPT_DIR="$( cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd )"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"

# Load environment variables from .env
if [ -f "$PROJECT_ROOT/.env" ]; then
    export $(cat "$PROJECT_ROOT/.env" | grep -v '^#' | xargs)
else
    echo "Error: .env file not found in $PROJECT_ROOT"
    echo "Please create .env file from .env.example and fill in your credentials"
    exit 1
fi

echo "=========================================="
echo "Supplier Management Database Migration"
echo "=========================================="
echo "Database: $DB_NAME on $DB_HOST:$DB_PORT"
echo "User: $DB_USER"
echo "=========================================="
echo ""

# Array of SQL files in order
SQL_FILES=(
    "$PROJECT_ROOT/dbscript/PCF-005-030000_0001-01-ddl-01.sql"
    "$PROJECT_ROOT/dbscript/PCF-005-030000_0001-01-ddl-02.sql"
    "$PROJECT_ROOT/dbscript/PCF-005-030000_0001-03-fnc-01.sql"
    "$PROJECT_ROOT/dbscript/PCF-005-030000_0001-04-trg-01.sql"
    "$PROJECT_ROOT/dbscript/PCF-005-030000_0001-05-dml-01.sql"
)

# Counter
TOTAL=${#SQL_FILES[@]}
CURRENT=0
FAILED=0

# Run each SQL file
for SQL_FILE in "${SQL_FILES[@]}"; do
    CURRENT=$((CURRENT + 1))
    FILENAME=$(basename "$SQL_FILE")

    echo "[$CURRENT/$TOTAL] Running: $FILENAME"

    if [ ! -f "$SQL_FILE" ]; then
        echo "✗ Error: File not found: $SQL_FILE"
        FAILED=$((FAILED + 1))
        continue
    fi

    PGPASSWORD="$DB_PASSWORD" /opt/homebrew/opt/libpq/bin/psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" -f "$SQL_FILE" 2>&1 | grep -v "^$"

    if [ ${PIPESTATUS[0]} -eq 0 ]; then
        echo "✓ Success: $FILENAME"
    else
        echo "✗ Failed: $FILENAME"
        FAILED=$((FAILED + 1))
    fi
    echo ""
done

echo "=========================================="
echo "Migration Summary"
echo "=========================================="
echo "Total files: $TOTAL"
echo "Succeeded: $((TOTAL - FAILED))"
echo "Failed: $FAILED"
echo "=========================================="

if [ $FAILED -eq 0 ]; then
    echo "✓ All migrations completed successfully!"
    exit 0
else
    echo "✗ Some migrations failed. Please check the errors above."
    exit 1
fi
