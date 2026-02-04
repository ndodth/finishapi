-- PCF-005-030000_0001-03-fnc-01.sql
-- Description: Create views for supplier and supplier-product queries
-- Author: System
-- Date: 2025-10-20
-- Dependencies: supplier, product, supplier_products, uom tables

BEGIN;

-- View: Active supplier products with full details
CREATE OR REPLACE VIEW v_active_supplier_products AS
SELECT
    sp.id,
    sp.supplier_id,
    s.code AS supplier_code,
    s.name AS supplier_name,
    s.contact_person AS supplier_contact_person,
    s.contact_phone AS supplier_contact_phone,
    s.contact_email AS supplier_contact_email,
    s.rating AS supplier_rating,
    sp.product_id,
    p.code AS product_code,
    p.name AS product_name,
    p.description AS product_description,
    sp.supplier_product_code,
    sp.supplier_product_name,
    sp.uom_id,
    u.code AS uom_code,
    u.name AS uom_name,
    sp.unit_price,
    sp.currency,
    sp.min_order_qty,
    sp.lead_time_days,
    sp.is_preferred,
    sp.effective_from,
    sp.effective_to,
    sp.notes,
    sp.created_at,
    sp.updated_at
FROM supplier_products sp
INNER JOIN supplier s ON sp.supplier_id = s.id
INNER JOIN product p ON sp.product_id = p.id
INNER JOIN uom u ON sp.uom_id = u.id
WHERE sp.active = true
  AND s.active = true
  AND p.active = true
  AND sp.effective_from <= CURRENT_TIMESTAMP
  AND (sp.effective_to IS NULL OR sp.effective_to > CURRENT_TIMESTAMP);

COMMENT ON VIEW v_active_supplier_products IS 'Active supplier-product mappings with full details';

-- View: Preferred suppliers per product
CREATE OR REPLACE VIEW v_preferred_suppliers AS
SELECT
    p.id AS product_id,
    p.code AS product_code,
    p.name AS product_name,
    p.base_uom_id,
    s.id AS supplier_id,
    s.code AS supplier_code,
    s.name AS supplier_name,
    s.contact_person,
    s.contact_phone,
    s.contact_email,
    s.rating AS supplier_rating,
    sp.id AS supplier_product_id,
    sp.supplier_product_code,
    sp.supplier_product_name,
    sp.uom_id,
    u.code AS uom_code,
    u.name AS uom_name,
    sp.unit_price,
    sp.currency,
    sp.lead_time_days,
    sp.min_order_qty,
    sp.effective_from,
    sp.effective_to
FROM supplier_products sp
INNER JOIN supplier s ON sp.supplier_id = s.id
INNER JOIN product p ON sp.product_id = p.id
INNER JOIN uom u ON sp.uom_id = u.id
WHERE sp.active = true
  AND sp.is_preferred = true
  AND s.active = true
  AND p.active = true
  AND sp.effective_from <= CURRENT_TIMESTAMP
  AND (sp.effective_to IS NULL OR sp.effective_to > CURRENT_TIMESTAMP);

COMMENT ON VIEW v_preferred_suppliers IS 'Preferred suppliers for each product';

-- View: Supplier summary with product count and average rating
CREATE OR REPLACE VIEW v_supplier_summary AS
SELECT
    s.id,
    s.code,
    s.name,
    s.contact_person,
    s.contact_phone,
    s.contact_email,
    s.payment_terms,
    s.rating,
    s.active,
    COUNT(DISTINCT sp.product_id) AS total_products,
    COUNT(DISTINCT CASE WHEN sp.is_preferred THEN sp.product_id END) AS preferred_products,
    SUM(CASE WHEN sp.active THEN 1 ELSE 0 END) AS active_product_mappings,
    s.created_at,
    s.updated_at
FROM supplier s
LEFT JOIN supplier_products sp ON s.id = sp.supplier_id
GROUP BY s.id, s.code, s.name, s.contact_person, s.contact_phone,
         s.contact_email, s.payment_terms, s.rating, s.active,
         s.created_at, s.updated_at;

COMMENT ON VIEW v_supplier_summary IS 'Supplier summary with product counts';

-- View: Product suppliers comparison (all suppliers for each product)
CREATE OR REPLACE VIEW v_product_suppliers_comparison AS
SELECT
    p.id AS product_id,
    p.code AS product_code,
    p.name AS product_name,
    sp.id AS supplier_product_id,
    s.id AS supplier_id,
    s.code AS supplier_code,
    s.name AS supplier_name,
    s.rating AS supplier_rating,
    sp.supplier_product_code,
    sp.uom_id,
    u.code AS uom_code,
    u.name AS uom_name,
    sp.unit_price,
    sp.currency,
    sp.min_order_qty,
    sp.lead_time_days,
    sp.is_preferred,
    sp.active,
    sp.effective_from,
    sp.effective_to,
    -- Calculate price ranking (1 = cheapest)
    ROW_NUMBER() OVER (
        PARTITION BY p.id, sp.uom_id
        ORDER BY sp.unit_price ASC
    ) AS price_rank,
    -- Calculate lead time ranking (1 = fastest)
    ROW_NUMBER() OVER (
        PARTITION BY p.id, sp.uom_id
        ORDER BY sp.lead_time_days ASC NULLS LAST
    ) AS lead_time_rank
FROM product p
LEFT JOIN supplier_products sp ON p.id = sp.product_id AND sp.active = true
LEFT JOIN supplier s ON sp.supplier_id = s.id AND s.active = true
LEFT JOIN uom u ON sp.uom_id = u.id
WHERE sp.effective_from <= CURRENT_TIMESTAMP
  AND (sp.effective_to IS NULL OR sp.effective_to > CURRENT_TIMESTAMP);

COMMENT ON VIEW v_product_suppliers_comparison IS 'Compare all suppliers for each product with price and lead time rankings';

-- Function: Get preferred supplier for a product
CREATE OR REPLACE FUNCTION get_preferred_supplier(
    p_product_id VARCHAR,
    p_uom_id VARCHAR DEFAULT NULL
)
RETURNS TABLE (
    supplier_id VARCHAR,
    supplier_code VARCHAR,
    supplier_name VARCHAR,
    supplier_product_id VARCHAR,
    unit_price NUMERIC,
    currency VARCHAR,
    lead_time_days INTEGER,
    min_order_qty NUMERIC
) AS $$
BEGIN
    RETURN QUERY
    SELECT
        sp.supplier_id,
        s.code AS supplier_code,
        s.name AS supplier_name,
        sp.id AS supplier_product_id,
        sp.unit_price,
        sp.currency,
        sp.lead_time_days,
        sp.min_order_qty
    FROM supplier_products sp
    INNER JOIN supplier s ON sp.supplier_id = s.id
    WHERE sp.product_id = p_product_id
      AND sp.active = true
      AND sp.is_preferred = true
      AND s.active = true
      AND sp.effective_from <= CURRENT_TIMESTAMP
      AND (sp.effective_to IS NULL OR sp.effective_to > CURRENT_TIMESTAMP)
      AND (p_uom_id IS NULL OR sp.uom_id = p_uom_id)
    ORDER BY sp.unit_price ASC
    LIMIT 1;
END;
$$ LANGUAGE plpgsql;

COMMENT ON FUNCTION get_preferred_supplier IS 'Get preferred supplier for a specific product and UOM';

-- Function: Get cheapest supplier for a product
CREATE OR REPLACE FUNCTION get_cheapest_supplier(
    p_product_id VARCHAR,
    p_uom_id VARCHAR DEFAULT NULL
)
RETURNS TABLE (
    supplier_id VARCHAR,
    supplier_code VARCHAR,
    supplier_name VARCHAR,
    supplier_product_id VARCHAR,
    unit_price NUMERIC,
    currency VARCHAR,
    lead_time_days INTEGER,
    min_order_qty NUMERIC
) AS $$
BEGIN
    RETURN QUERY
    SELECT
        sp.supplier_id,
        s.code AS supplier_code,
        s.name AS supplier_name,
        sp.id AS supplier_product_id,
        sp.unit_price,
        sp.currency,
        sp.lead_time_days,
        sp.min_order_qty
    FROM supplier_products sp
    INNER JOIN supplier s ON sp.supplier_id = s.id
    WHERE sp.product_id = p_product_id
      AND sp.active = true
      AND s.active = true
      AND sp.effective_from <= CURRENT_TIMESTAMP
      AND (sp.effective_to IS NULL OR sp.effective_to > CURRENT_TIMESTAMP)
      AND (p_uom_id IS NULL OR sp.uom_id = p_uom_id)
    ORDER BY sp.unit_price ASC
    LIMIT 1;
END;
$$ LANGUAGE plpgsql;

COMMENT ON FUNCTION get_cheapest_supplier IS 'Get cheapest supplier for a specific product and UOM';

COMMIT;
