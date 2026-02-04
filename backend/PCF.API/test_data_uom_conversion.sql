-- Sample Data for UOM Conversion Testing
-- Run this script to set up test data

-- 1. Insert test UOMs
INSERT INTO uom (id, code, name, created_at, updated_at) VALUES
('uom-kg', 'KG', 'Kilogram', NOW(), NOW()),
('uom-box', 'BOX', 'Box', NOW(), NOW()),
('uom-pcs', 'PCS', 'Pieces', NOW(), NOW())
ON CONFLICT (id) DO NOTHING;

-- 2. Insert test ProductSku
INSERT INTO product_sku (id, name, created_at, updated_at) VALUES
('product-001', 'Test Product A', NOW(), NOW()),
('product-002', 'Test Product B', NOW(), NOW())
ON CONFLICT (id) DO NOTHING;

-- 3. Insert ProductSku UOM configurations
-- Product 001: Base UOM = KG, 1 Box = 3 KG
INSERT INTO product_sku_uoms (id, product_sku_id, uom_id, ratio_to_base, is_base_uom, is_default_sell, effective_from, created_at, updated_at) VALUES
('psu-001-kg', 'product-001', 'uom-kg', 1.0, true, true, '2024-01-01', NOW(), NOW()),
('psu-001-box', 'product-001', 'uom-box', 3.0, false, false, '2024-01-01', NOW(), NOW())
ON CONFLICT (id) DO NOTHING;

-- Product 002: Base UOM = PCS, 1 Box = 12 PCS
INSERT INTO product_sku_uoms (id, product_sku_id, uom_id, ratio_to_base, is_base_uom, is_default_sell, effective_from, created_at, updated_at) VALUES
('psu-002-pcs', 'product-002', 'uom-pcs', 1.0, true, true, '2024-01-01', NOW(), NOW()),
('psu-002-box', 'product-002', 'uom-box', 12.0, false, false, '2024-01-01', NOW(), NOW())
ON CONFLICT (id) DO NOTHING;

-- 4. Insert test Warehouse
INSERT INTO warehouse (id, code, name, status, created_at, updated_at) VALUES
('wh-001', 'WH001', 'Main Warehouse', 'ACTIVE', NOW(), NOW()),
('wh-002', 'WH002', 'Secondary Warehouse', 'ACTIVE', NOW(), NOW())
ON CONFLICT (id) DO NOTHING;

-- 5. Insert test StockLots
-- Stock in KG (for product that BOM specifies in boxes)
INSERT INTO stock_lots (id, product_sku_id, uom_id, quantity, unit_cost, warehouse_id, status, lot_number, created_at, updated_at) VALUES
('sl-001', 'product-001', 'uom-kg', 15.0, 100.0, 'wh-001', 'ACTIVE', 'LOT001-KG', NOW(), NOW()),
('sl-002', 'product-001', 'uom-box', 2.0, 300.0, 'wh-001', 'ACTIVE', 'LOT002-BOX', NOW(), NOW()),
('sl-003', 'product-002', 'uom-pcs', 50.0, 10.0, 'wh-001', 'ACTIVE', 'LOT003-PCS', NOW(), NOW())
ON CONFLICT (id) DO NOTHING;

-- 6. Insert test BOM and BOM Lines
INSERT INTO bom (id, product_sku_id, version, quantity, status, bom_type, created_at, updated_at) VALUES
('bom-001', 'finished-product-001', '1.0', 1.0, 'ACTIVE', 'PRODUCTION', NOW(), NOW())
ON CONFLICT (id) DO NOTHING;

-- BOM requires 2 boxes of product-001 (but we have stock in kg)
INSERT INTO bom_lines (id, bom_id, material_id, uom_id, quantity, seq, consumption_type, created_at) VALUES
('bl-001', 'bom-001', 'product-001', 'uom-box', 2.0, 1, 'FIXED', NOW()),
('bl-002', 'bom-001', 'product-002', 'uom-box', 1.0, 2, 'FIXED', NOW())
ON CONFLICT (id) DO NOTHING;

-- 7. Insert test Production Order
INSERT INTO production_orders (id, order_id, production_line_id, product_sku_id, bom_id, target_quantity, uom_id, production_date, status, created_at, updated_at) VALUES
('po-001', 'ORDER-001', 'line-001', 'finished-product-001', 'bom-001', 5.0, 'uom-pcs', '2024-12-16', 'OPEN', NOW(), NOW())
ON CONFLICT (id) DO NOTHING;