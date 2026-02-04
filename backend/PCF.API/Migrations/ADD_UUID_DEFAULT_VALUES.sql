-- Enable UUID extension if not already enabled
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- Add default UUID generation for production tables
ALTER TABLE production_lines 
    ALTER COLUMN id SET DEFAULT uuid_generate_v4()::varchar(64);

ALTER TABLE production_line_customers 
    ALTER COLUMN id SET DEFAULT uuid_generate_v4()::varchar(64);

ALTER TABLE production_orders 
    ALTER COLUMN id SET DEFAULT uuid_generate_v4()::varchar(64);

ALTER TABLE production_batches 
    ALTER COLUMN id SET DEFAULT uuid_generate_v4()::varchar(64);

ALTER TABLE stock_moves 
    ALTER COLUMN id SET DEFAULT uuid_generate_v4()::varchar(64);

-- Note: stock_lots already has default value, but ensure it's correct
ALTER TABLE stock_lots 
    ALTER COLUMN id SET DEFAULT uuid_generate_v4()::varchar(64);

ALTER TABLE material_requisitions 
    ALTER COLUMN id SET DEFAULT uuid_generate_v4()::varchar(64);

ALTER TABLE material_requisition_lines 
    ALTER COLUMN id SET DEFAULT uuid_generate_v4()::varchar(64);

-- Verify the changes
SELECT 
    table_name, 
    column_name, 
    column_default
FROM information_schema.columns
WHERE table_name IN (
    'production_lines', 
    'production_line_customers', 
    'production_orders', 
    'production_batches', 
    'stock_moves',
    'stock_lots',
    'material_requisitions',
    'material_requisition_lines'
)
AND column_name = 'id'
ORDER BY table_name;
