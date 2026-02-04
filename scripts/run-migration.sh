#!/bin/bash

# Database Migration Script
# This script runs SQL migration files using credentials from .env file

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

# Check if SQL file is provided
if [ -z "$1" ]; then
    echo "Usage: $0 <sql_file>"
    echo "Example: $0 ../dbscript/PCF-005-030000_0001-01-ddl-01.sql"
    exit 1
fi

SQL_FILE="$1"

# Check if SQL file exists
if [ ! -f "$SQL_FILE" ]; then
    echo "Error: SQL file not found: $SQL_FILE"
    exit 1
fi

# Run the SQL file
echo "Running migration: $SQL_FILE"
echo "Database: $DB_NAME on $DB_HOST:$DB_PORT"
echo "User: $DB_USER"
echo "---"

PGPASSWORD="$DB_PASSWORD" /opt/homebrew/opt/libpq/bin/psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" -f "$SQL_FILE"

if [ $? -eq 0 ]; then
    echo "---"
    echo "✓ Migration completed successfully"
else
    echo "---"
    echo "✗ Migration failed"
    exit 1
fi
