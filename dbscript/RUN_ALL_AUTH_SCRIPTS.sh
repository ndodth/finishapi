#!/bin/bash

# ============================================================================
# Script: RUN_ALL_AUTH_SCRIPTS.sh
# Description: รัน SQL scripts ทั้งหมดสำหรับ Authentication System
# Usage: ./RUN_ALL_AUTH_SCRIPTS.sh
# ============================================================================

# Colors for output
GREEN='\033[0;32m'
RED='\033[0;31m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Database connection details (from appsettings.json)
DB_HOST="localhost"
DB_NAME="pcfdb"
DB_USER="pcfapp"
DB_PASSWORD="Pa\$\$w0rd.PCF"
DB_PORT="5432"

# Export password for psql
export PGPASSWORD="$DB_PASSWORD"

echo -e "${BLUE}======================================${NC}"
echo -e "${BLUE}Authentication System Installation${NC}"
echo -e "${BLUE}======================================${NC}"
echo ""

# Check if psql is available
if ! command -v psql &> /dev/null; then
    echo -e "${RED}Error: psql command not found${NC}"
    echo "Please install PostgreSQL client tools"
    exit 1
fi

# Test database connection
echo -e "${YELLOW}Testing database connection...${NC}"
if psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" -c "SELECT 1" &> /dev/null; then
    echo -e "${GREEN}✓ Database connection successful${NC}"
else
    echo -e "${RED}✗ Failed to connect to database${NC}"
    echo "Please check your database configuration"
    exit 1
fi
echo ""

# Function to run SQL file
run_sql_file() {
    local file=$1
    local description=$2

    echo -e "${YELLOW}Running: ${file}${NC}"
    echo -e "Description: ${description}"

    if psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" -f "$file" > /dev/null 2>&1; then
        echo -e "${GREEN}✓ Success${NC}"
        return 0
    else
        echo -e "${RED}✗ Failed${NC}"
        echo "Attempting to show error details..."
        psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" -f "$file"
        return 1
    fi
    echo ""
}

# Change to script directory
cd "$(dirname "$0")"

# Run scripts in order
echo -e "${BLUE}Step 1: Creating core auth tables...${NC}"
run_sql_file "PCF-002-020000_0001-01-ddl-01.sql" "Core tables (users, roles, permissions, relationships)"
echo ""

echo -e "${BLUE}Step 2: Creating audit and session tables...${NC}"
run_sql_file "PCF-002-020000_0001-01-ddl-02.sql" "Audit & session tables"
echo ""

echo -e "${BLUE}Step 3: Creating helper functions...${NC}"
run_sql_file "PCF-002-020000_0001-03-fnc-01.sql" "Helper functions (9 functions)"
echo ""

echo -e "${BLUE}Step 4: Creating triggers...${NC}"
run_sql_file "PCF-002-020000_0001-04-trg-01.sql" "Triggers for automation"
echo ""

echo -e "${BLUE}Step 5: Inserting seed data (roles & permissions)...${NC}"
run_sql_file "PCF-002-020000_0001-05-dml-01.sql" "Seed data for roles and permissions"
echo ""

echo -e "${BLUE}Step 6: Creating default users...${NC}"
run_sql_file "PCF-002-020000_0001-05-dml-02.sql" "Default users (admin + test users)"
echo ""

# Run tests
echo -e "${BLUE}======================================${NC}"
echo -e "${BLUE}Running Tests${NC}"
echo -e "${BLUE}======================================${NC}"
echo ""

psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" -f "TEST_AUTH_SCRIPTS.sql"

echo ""
echo -e "${BLUE}======================================${NC}"
echo -e "${GREEN}Installation Complete!${NC}"
echo -e "${BLUE}======================================${NC}"
echo ""
echo -e "${YELLOW}Default Admin Credentials:${NC}"
echo "  Username: admin"
echo "  Password: Admin@123"
echo ""
echo -e "${YELLOW}Test Users:${NC}"
echo "  manager    / Manager@123"
echo "  purchaser  / Purchaser@123"
echo "  warehouse  / Warehouse@123"
echo "  sales      / Sales@123"
echo "  viewer     / Viewer@123"
echo ""
echo -e "${RED}⚠️  IMPORTANT: Change all default passwords in production!${NC}"
echo ""

# Unset password
unset PGPASSWORD
