-- ============================================
-- INSERT Master Data for Sales Order Upload
-- วันที่: 21/11/2025
-- ============================================

-- 1. INSERT Regions (ต้องมีก่อนเพราะ warehouses มี FK ไป regions)
-- ============================================
INSERT INTO regions (id, name, created_at, updated_at, created_by, updated_by)
VALUES 
    ('REGION-5A', '{"th":"เขต 5A","en":"Region 5A"}', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016'),
    ('REGION-5B', '{"th":"เขต 5B","en":"Region 5B"}', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016'),
    ('REGION-6D', '{"th":"เขต 6D","en":"Region 6D"}', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016')
ON CONFLICT (id) DO NOTHING;

-- 2. INSERT Warehouses
-- ============================================
INSERT INTO warehouses (id, code, name, warehouse_type, region_id, active, created_at, updated_at, created_by, updated_by)
VALUES 
    ('WH-9409', '9409', '{"th":"สาขาโชคชัย โคราช","en":"สาขาโชคชัย โคราช"}', 'BRANCH', 'REGION-5B', TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016'),
    ('WH-9417', '9417', '{"th":"สาขาพระพุทธศรีไชโย โคราช","en":"สาขาพระพุทธศรีไชโย โคราช"}', 'BRANCH', 'REGION-5A', TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016'),
    ('WH-9418', '9418', '{"th":"สาขานิคมสุรนารี โคราช","en":"สาขานิคมสุรนารี โคราช"}', 'BRANCH', 'REGION-5A', TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016'),
    ('WH-9430', '9430', '{"th":"สาขาทุ่งฝน","en":"สาขาทุ่งฝน"}', 'BRANCH', 'REGION-6D', TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016')
ON CONFLICT (code) DO NOTHING;

-- 3. INSERT UOMs (หน่วยนับ)
-- ============================================
INSERT INTO uoms (id, code, name, active, created_at, updated_at)
VALUES 
    ('UOM-PACK', 'pack', 'Pack', TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT (code) DO NOTHING;

-- 4. INSERT Products
-- ============================================
INSERT INTO products (id, code, name, active, created_at, updated_at, created_by, updated_by)
VALUES 
    ('PROD-1600000074', '1600000074', '{"th":"ฟักทอง SOR แพคละ","en":"ฟักทอง SOR แพคละ"}', TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016'),
    ('PROD-1600000098', '1600000098', '{"th":"เห็ดเม็ดข้าว SOR แพคละ","en":"เห็ดเม็ดข้าว SOR แพคละ"}', TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016'),
    ('PROD-1600000004', '1600000004', '{"th":"หัวปลี SOR แพคละ","en":"หัวปลี SOR แพคละ"}', TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016'),
    ('PROD-1600000026', '1600000026', '{"th":"กวางตุ้งใช้ทั่ว SOR แพคละ","en":"กวางตุ้งใช้ทั่ว SOR แพคละ"}', TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016')
ON CONFLICT (code) DO NOTHING;

-- 5. INSERT Product SKUs
-- ============================================
INSERT INTO product_skus (
    id, product_id, sku_code, name, barcode, 
    product_type, uom_id, 
    is_purchasable, is_producible, is_sellable, is_stockable,
    active, created_at, updated_at, created_by, updated_by
)
VALUES 
    ('SKU-1600000074', 'PROD-1600000074', '1600000074', '{"th":"ฟักทอง SOR แพคละ","en":"ฟักทอง SOR แพคละ"}', '1600000074', 'FINISHED_GOOD', 'UOM-PACK', TRUE, FALSE, TRUE, TRUE, TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016'),
    ('SKU-1600000098', 'PROD-1600000098', '1600000098', '{"th":"เห็ดเม็ดข้าว SOR แพคละ","en":"เห็ดเม็ดข้าว SOR แพคละ"}', '1600000098', 'FINISHED_GOOD', 'UOM-PACK', TRUE, FALSE, TRUE, TRUE, TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016'),
    ('SKU-1600000004', 'PROD-1600000004', '1600000004', '{"th":"หัวปลี SOR แพคละ","en":"หัวปลี SOR แพคละ"}', '1600000004', 'FINISHED_GOOD', 'UOM-PACK', TRUE, FALSE, TRUE, TRUE, TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016'),
    ('SKU-1600000026', 'PROD-1600000026', '1600000026', '{"th":"กวางตุ้งใช้ทั่ว SOR แพคละ","en":"กวางตุ้งใช้ทั่ว SOR แพคละ"}', '1600000026', 'FINISHED_GOOD', 'UOM-PACK', TRUE, FALSE, TRUE, TRUE, TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'USR-2025110016', 'USR-2025110016')
ON CONFLICT (sku_code) DO NOTHING;

-- 6. ตรวจสอบว่ามี User ID อยู่จริง (สำคัญมาก!)
-- ============================================
-- ถ้ายังไม่มี user ต้อง INSERT ก่อน
-- ตัวอย่าง:
-- INSERT INTO users (id, username, email, active, created_at, updated_at)
-- VALUES ('USR-2025110016', 'system_user', 'system@example.com', TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
-- ON CONFLICT (id) DO NOTHING;

-- 7. ตรวจสอบข้อมูล Customer
-- ============================================
-- ต้องแน่ใจว่า Customer ID ที่จะใช้มีอยู่จริงในตาราง customers
-- SELECT id, code, name FROM customers WHERE id = 'YOUR_CUSTOMER_ID';

-- ============================================
-- คำสั่งตรวจสอบข้อมูล
-- ============================================

-- ตรวจสอบ Regions
SELECT 'Regions' as table_name, COUNT(*) as count FROM regions WHERE id IN ('REGION-5A', 'REGION-5B', 'REGION-6D');

-- ตรวจสอบ Warehouses
SELECT 'Warehouses' as table_name, COUNT(*) as count FROM warehouses WHERE code IN ('9409', '9417', '9418', '9430');

-- ตรวจสอบ Products
SELECT 'Products' as table_name, COUNT(*) as count FROM products WHERE code IN ('1600000074', '1600000098', '1600000004', '1600000026');

-- ตรวจสอบ Product SKUs
SELECT 'Product SKUs' as table_name, COUNT(*) as count FROM product_skus WHERE sku_code IN ('1600000074', '1600000098', '1600000004', '1600000026');

-- ตรวจสอบ User
SELECT 'Users' as table_name, COUNT(*) as count FROM users WHERE id = 'USR-2025110016';

-- ============================================
-- หมายเหตุ
-- ============================================
-- 1. ต้องรัน script นี้ก่อนที่จะ upload Excel file
-- 2. ต้องแน่ใจว่ามี User ID 'USR-2025110016' อยู่ในตาราง users
-- 3. ต้องแน่ใจว่ามี Customer ID ที่จะใช้อยู่ในตาราง customers
-- 4. ถ้าตาราง regions ไม่มี region_id ต้องปรับ INSERT statement ให้ตรงกับโครงสร้างจริง
