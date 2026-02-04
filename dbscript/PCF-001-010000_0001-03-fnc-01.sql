-- --------------------------------------------------------
-- Company:           Syaco Co., Ltd. 
-- Organization:      Syaco DEV@2025
-- Project:	          GOJO-SYC
-- Database Name:     sycdb
-- Version:           1.0.0
-- Author:            CHKK
-- Date Created:      2025-01-15
-- --------------------------------------------------------

-- Function: set_seq_valmax

CREATE OR REPLACE FUNCTION set_seq_valmax
(
	schema_name name,
	table_name name DEFAULT NULL::name,
	raise_notice boolean DEFAULT false
)
RETURNS void AS
$$

-- Sets all the sequences in the schema "schema_name" to the max(id) of every table (or a specific table, if name is supplied)
-- Examples:
-- 	SELECT set_seq_valmax('public');
-- 	SELECT set_seq_valmax('public','mytable');
-- 	SELECT set_seq_valmax('public',null,true);
-- 	SELECT set_seq_valmax('public','mytable',true);

DECLARE
	row_data RECORD;
	sql_code TEXT;

BEGIN
	IF ((SELECT COUNT(*) FROM pg_namespace WHERE nspname = schema_name) = 0) THEN
		RAISE EXCEPTION 'The schema "%" does not exist', schema_name;
	END IF;

	FOR sql_code IN
		SELECT 'SELECT SETVAL(' || quote_literal(n.nspname || '.' || quote_ident(s.relname)) || ', (SELECT COALESCE(MAX(' || quote_ident(c.attname) || '), 0)+1 ' || 
               'FROM ' || quote_ident(n.nspname) || '.' || quote_ident(t.relname) || '), FALSE);' AS sql_code
		FROM pg_class AS s
			JOIN pg_depend AS d ON (s.oid = d.objid)
			JOIN pg_class AS t ON (d.refobjid = t.oid)
			JOIN pg_attribute AS c ON (d.refobjid = c.attrelid AND d.refobjsubid = c.attnum)
			JOIN pg_namespace AS n ON (n.oid = s.relnamespace)
		WHERE s.relkind = 'S' 
          AND n.nspname = schema_name 
          AND (t.relname = table_name OR table_name IS NULL)
		ORDER BY s.relname
	LOOP
		IF (raise_notice) THEN
			RAISE NOTICE 'sql_code: %', sql_code;
		END IF;
		EXECUTE sql_code;
	END LOOP;
END;
$$
LANGUAGE plpgsql VOLATILE;

--------------------------------------------------------------------------------------------------------------------------------------------------------

-- Function: set_update_at

-- CREATE OR REPLACE FUNCTION set_updated_at()
-- RETURNS trigger
-- LANGUAGE plpgsql AS
-- $function$
-- BEGIN
-- 	NEW.updated_at = NOW();
-- 	RETURN NEW;
-- END;
-- $function$
-- ;

-- สร้าง function สำหรับอัพเดท updated_at timestamp
CREATE OR REPLACE FUNCTION set_updated_at()
RETURNS TRIGGER
LANGUAGE plpgsql
SECURITY DEFINER
AS $$
BEGIN
    -- ตรวจสอบว่าเป็น UPDATE operation และมีการเปลี่ยนแปลงจริงๆ
    IF TG_OP != 'UPDATE' THEN
        RETURN NEW;
    END IF;

    -- ตรวจสอบว่ามี column updated_at หรือไม่
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE LOWER(table_name) = LOWER(TG_TABLE_NAME::VARCHAR) 
          AND LOWER(column_name) = LOWER('updated_at') 
          AND table_schema = current_schema()
    ) THEN
        RAISE NOTICE 'Table ''%'' does not have an ''updated_at'' column.', TG_TABLE_NAME;
        RETURN NEW;
    END IF;

    -- เช็คว่ามีการเปลี่ยนแปลงจริงๆ หรือไม่ (ยกเว้น updated_at column)
    IF OLD IS DISTINCT FROM NEW THEN
        NEW.updated_at = CURRENT_TIMESTAMP;
    END IF;
    
    RETURN NEW;
EXCEPTION
    WHEN OTHERS THEN
        -- Log error และ return NEW เพื่อไม่ให้ operation ล้มเหลว
        RAISE WARNING 'Error in set_updated_at trigger: %', SQLERRM;
        RETURN NEW;
END;
$$;

-- สร้าง trigger helper function เพื่อให้ใช้งานง่าย
CREATE OR REPLACE FUNCTION add_updated_at_trigger(table_name TEXT)
RETURNS VOID
LANGUAGE plpgsql
AS $$
BEGIN
    EXECUTE format('
        CREATE TRIGGER trg_set_updated_at
        BEFORE UPDATE ON %I
        FOR EACH ROW
        EXECUTE FUNCTION set_updated_at();
    ', table_name);
END;
$$;

-- ตัวอย่างการใช้งาน:
-- SELECT add_updated_at_trigger('users');
-- SELECT add_updated_at_trigger('products');

-- หรือสร้าง trigger แบบ manual:
-- CREATE TRIGGER trigger_set_updated_at
--     BEFORE UPDATE ON your_table_name
--     FOR EACH ROW
--     EXECUTE FUNCTION set_updated_at();

--------------------------------------------------------------------------------------------------------------------------------------------------------

-- Function: get_next_key

-- DROP FUNCTION get_next_key(text, text, bool);

CREATE OR REPLACE FUNCTION get_next_key(
    p_key_table text, 
    p_fk_value text DEFAULT NULL::text, 
    p_debug boolean DEFAULT false
)
RETURNS text
LANGUAGE plpgsql
AS $function$
DECLARE
    v_config RECORD;
    v_keygen RECORD;
    v_fk_value TEXT := '';
    v_key_prefix TEXT;
    v_key TEXT;
    v_reset_where TEXT := '';
    v_on_year INT := EXTRACT(YEAR FROM CURRENT_DATE)::INT;
    v_on_month INT := EXTRACT(MONTH FROM CURRENT_DATE)::INT;
    v_on_week INT := EXTRACT(WEEK FROM CURRENT_DATE)::INT;
    v_on_day INT := EXTRACT(DAY FROM CURRENT_DATE)::INT;
    v_fmt_runno TEXT;
    v_last_runno BIGINT := 0;
    v_next_runno BIGINT;
    v_found BOOLEAN := FALSE;
	v_sql TEXT;
BEGIN
    -- Step 1: Get key configuration
    SELECT *
    INTO v_config
    FROM key_config
    WHERE key_table = p_key_table
    FOR UPDATE;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Key configuration not found for table %', p_key_table;
    END IF;

    IF p_debug THEN
        RAISE NOTICE 'Fetched config: %', row_to_json(v_config);
    END IF;

    -- Step 2: Resolve foreign key prefix if needed
    IF COALESCE(NULLIF(p_fk_value, ''), NULL) IS NOT NULL AND 
       COALESCE(NULLIF(v_config.prefix_table, ''), NULL) IS NOT NULL AND 
       COALESCE(NULLIF(v_config.prefix_column, ''), NULL) IS NOT NULL AND 
       COALESCE(NULLIF(v_config.prefix_column_ref, ''), NULL) IS NOT NULL THEN
       
        EXECUTE format(
            'SELECT %I FROM %I WHERE %I = $1',
            v_config.prefix_column, v_config.prefix_table, v_config.prefix_column_ref
        ) INTO v_fk_value USING p_fk_value;

        v_fk_value := COALESCE(v_fk_value, '');
    END IF;

    IF p_debug THEN
        RAISE NOTICE 'Resolved fk_value: %', v_fk_value;
    END IF;

    -- Step 3: Reset logic
    CASE v_config.reset_by
        WHEN 'year' THEN
            v_reset_where := format('AND on_year = %s', v_on_year);
            v_on_month := 0; v_on_week := 0; v_on_day := 0;
        WHEN 'month' THEN
            v_reset_where := format('AND on_year = %s AND on_month = %s', v_on_year, v_on_month);
            v_on_week := 0; v_on_day := 0;
        WHEN 'week' THEN
            v_reset_where := format('AND on_year = %s AND on_week = %s', v_on_year, v_on_week);
            v_on_month := 0; v_on_day := 0;
        WHEN 'day' THEN
            v_reset_where := format('AND on_year = %s AND on_month = %s AND on_day = %s', v_on_year, v_on_month, v_on_day);
        ELSE
            v_on_year := 0; v_on_month := 0; v_on_week := 0; v_on_day := 0;
            v_reset_where := '';
    END CASE;

    -- Set default pattern if none specified
    v_config.key_format := COALESCE(NULLIF(v_config.key_format, ''), '{PREFIX}{SEPARATOR}{FK}{SEPARATOR}{YEAR}{MONTH}{DAY}{RUNNO}{SUFFIX}');
    -- RAISE NOTICE 'Key v_config.key_format: %', v_config.key_format;

    IF NULLIF(v_config.prefix_table, '') IS NULL THEN
        -- RAISE NOTICE 'Key v_config.reset_by: %', COALESCE(NULLIF(v_config.reset_by, ''), 'none');
        IF COALESCE(NULLIF(v_config.reset_by, ''), 'none') = 'none' THEN 
            v_config.key_format := '{PREFIX}{SEPARATOR}{RUNNO}{SUFFIX}'; 
            -- RAISE NOTICE 'Key v_config.key_format: %', v_config.key_format;
        ELSE
            v_config.key_format := '{PREFIX}{SEPARATOR}{YEAR}{MONTH}{DAY}{RUNNO}{SUFFIX}';
            -- RAISE NOTICE 'Key v_config.key_format: %', v_config.key_format;
        END IF;
    END IF;

    -- Build custom key inline
    v_key := v_config.key_format;
    -- RAISE NOTICE 'Key FORMAT: %', v_key;
    v_key := REPLACE(v_key, '{PREFIX}', COALESCE(v_config.prefix, ''));
    -- RAISE NOTICE 'Key PREFIX: %', v_key;
    v_key := REPLACE(v_key, '{FK}', COALESCE(v_fk_value, ''));
    -- RAISE NOTICE 'Key FK: %', v_key;
    v_key := REPLACE(v_key, '{SEPARATOR}', COALESCE(v_config.separator, ''));
    -- RAISE NOTICE 'Key SEPARATOR: %', v_key;
    v_key := REPLACE(v_key, '{YEAR}', COALESCE(NULLIF(v_on_year::TEXT, '0'), ''));
    -- RAISE NOTICE 'Key YEAR: %', v_key;
    v_key := REPLACE(v_key, '{MONTH}', COALESCE(NULLIF(LPAD(v_on_month::TEXT, 2, '0'), '00'), ''));
    -- RAISE NOTICE 'Key MONTH: %', v_key;
    v_key := REPLACE(v_key, '{WEEK}', COALESCE(NULLIF(LPAD(v_on_week::TEXT, 2, '0'), '00'), ''));
    -- RAISE NOTICE 'Key WEEK: %', v_key;
    v_key := REPLACE(v_key, '{DAY}', COALESCE(NULLIF(LPAD(v_on_day::TEXT, 2, '0'), '00'), ''));
    -- RAISE NOTICE 'Key DAY: %', v_key;
    v_key := REPLACE(v_key, '{SUFFIX}', COALESCE(v_config.suffix, ''));
    -- RAISE NOTICE 'Key SUFFIX: %', v_key;

    -- Step 4: Build key prefix
    v_key_prefix := REPLACE(v_key, '{SEPARATOR}{RUNNO}{SEPARATOR}', '-');
    v_key_prefix := REPLACE(v_key, '{RUNNO}', '');

    IF p_debug THEN
        RAISE NOTICE 'Key Prefix: %', v_key_prefix;
        -- RAISE NOTICE 'Key Table: %', v_config.key_table;
        -- RAISE NOTICE 'Key Where: %', v_reset_where;
    END IF;

    v_key_prefix := REPLACE(v_key_prefix, v_config.separator||v_config.separator, '-');
    IF RIGHT(v_key_prefix, 1) = v_config.separator THEN
        v_key_prefix := LEFT(v_key_prefix, LENGTH(v_key_prefix)-1);
    END IF;

    IF p_debug THEN
        RAISE NOTICE 'Key Prefix: %', v_key_prefix;
        -- RAISE NOTICE 'Key Table: %', v_config.key_table;
        -- RAISE NOTICE 'Key Where: %', v_reset_where;
    END IF;

    -- Step 5: Fetch current key generation
    v_sql := format(
        'SELECT last_runno FROM key_generated 
         WHERE key_table = %L AND key_prefix = %L %s',
        v_config.key_table, v_key_prefix, v_reset_where
    );
    
    EXECUTE v_sql INTO v_last_runno;
    v_last_runno := COALESCE(v_last_runno, 0);


    IF p_debug THEN
        RAISE NOTICE 'Last Runno: %', v_keygen.last_runno;
    END IF;

    -- Step 6: Generate next Key
    v_next_runno := v_last_runno + 1;

    -- Prepare formatted runno
    v_fmt_runno := LPAD(v_next_runno::TEXT, v_config.run_size, '0');
    IF p_debug THEN
        RAISE NOTICE 'Generated Format Runno: %', v_fmt_runno;
        RAISE NOTICE 'Generated Key Format Runno: %', v_key;
    END IF;

    v_key := REPLACE(v_key, '{RUNNO}', v_fmt_runno);
    IF p_debug THEN
        RAISE NOTICE 'Generated Key: %', v_key;
    END IF;

    -- Step 7: UPSERT for key_generated table

    INSERT INTO key_generated (
        key_table, key_prefix, on_year, on_month, on_week, on_day, last_runno, last_key
    )
    VALUES (
		v_config.key_table, v_key_prefix, v_on_year, v_on_month, v_on_week, v_on_day, v_next_runno, v_key
	)
    ON CONFLICT (key_table, key_prefix) 
    DO UPDATE SET 
        last_runno = EXCLUDED.last_runno,
        last_key = EXCLUDED.last_key;

    RETURN v_key;
END;
$function$
;


--------------------------------------------------------------------------------------------------------------------------------------------------------

-- Triger function: generate_key_id

-- DROP FUNCTION generate_key_id();

CREATE OR REPLACE FUNCTION generate_key_id()
 RETURNS trigger
 LANGUAGE plpgsql
AS $function$
DECLARE
	config_rec RECORD;
    v_field_value VARCHAR(50);
	v_key_column_value VARCHAR;
	v_new_key VARCHAR;
	new_jsonb JSONB;
	sql_query TEXT;
BEGIN
    -- Verify INSERT operation only
    IF TG_OP != 'INSERT' THEN
        RETURN NEW;
    END IF;

    -- Get config of TG_TABLE_NAME
    SELECT * INTO config_rec
    FROM key_config
    WHERE key_table = TG_TABLE_NAME AND active = TRUE;
--	RAISE NOTICE 'Config loaded: %', row_to_json(config_rec);

    -- Check NEW.key_column has a value
    EXECUTE format('SELECT ($1).%I', config_rec.key_column) 
    USING NEW
    INTO v_key_column_value;
--    RAISE NOTICE 'Key Column Value: %', v_key_column_value;

    IF v_key_column_value IS NOT NULL AND v_key_column_value != '' THEN
        RAISE NOTICE 'ID already exists on ''%'': %', config_rec.key_column, v_key_column_value;
        RETURN NEW;
    END IF;

    -- Generate the key for the TG_TABLE_NAME table using a specific configuration ID (e.g., code = xxxxx)
    -- We assume that code = 'xxxxx' in key_config has 'reset_by' set to NULL for continuous numbering.
    RAISE NOTICE 'Generate key for ''%''.', TG_TABLE_NAME;
    RAISE NOTICE '''%'': %', TG_TABLE_NAME, row_to_json(NEW);

    -- RAISE NOTICE 'Column FK: %', config_rec.key_table_column_fk;

    IF config_rec.key_table_column_fk IS NOT NULL AND config_rec.key_table_column_fk <> '' THEN
        EXECUTE format(
            'SELECT ($1).%I', config_rec.key_table_column_fk
        ) USING NEW
        INTO v_field_value;
    END IF;

--    RAISE NOTICE 'Field Value: %', v_field_value;

    EXECUTE format(
        'SELECT get_next_key(%L, %L);', TG_TABLE_NAME::VARCHAR, v_field_value
    ) INTO v_new_key;

--	RAISE NOTICE 'New Key: %', v_new_key;

    -- Convert NEW to JSONB
    new_jsonb := to_jsonb(NEW);
--    RAISE NOTICE 'New JSON: %', new_jsonb;

    -- Update new key value to JSONB
    new_jsonb := jsonb_set(new_jsonb, ARRAY[config_rec.key_column], to_jsonb(v_new_key));
    
    -- Create dynamic SQL with TG_TABLE_NAME
    sql_query := format('SELECT * FROM jsonb_populate_record(null::%I, $1)', TG_TABLE_NAME);
    
    -- Execute and store to NEW
    EXECUTE sql_query USING new_jsonb INTO NEW;

    RAISE NOTICE 'Key Column ''%'': %', config_rec.key_column, v_new_key;
	RAISE NOTICE '''%'': %', TG_TABLE_NAME, row_to_json(NEW);

    RETURN NEW;
END;
$function$
;


--------------------------------------------------------------------------------------------------------------------------------------------------------

CREATE OR REPLACE FUNCTION create_trg_set_table_key() 
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_table_name VARCHAR(50);
    v_sql VARCHAR(1000);
BEGIN
    -- Verify trigger operation
    IF TG_OP = 'INSERT' OR TG_OP = 'UPDATE' THEN
        v_sql := format('CREATE OR REPLACE TRIGGER trg_set_%I_key
                        BEFORE INSERT ON %I
                        FOR EACH ROW
                        EXECUTE FUNCTION generate_key_id();', 
                        lower(NEW.key_table), lower(NEW.key_table));
		RAISE NOTICE 'INSERT or UPDATE Complete';
    ELSIF TG_OP = 'DELETE' THEN
--		RAISE NOTICE 'DELETE';
        v_sql := format('DROP TRIGGER IF EXISTS trg_set_%I_key ON %I;', 
                        lower(OLD.key_table), lower(OLD.key_table));
		RAISE NOTICE 'DELETE Complete.';
    END IF;

    -- RAISE NOTICE 'v_sql: %', v_sql;

    EXECUTE v_sql;

    RETURN NEW;
END;
$$;


CREATE OR REPLACE TRIGGER trg_set_key_table
AFTER INSERT OR UPDATE OR DELETE ON key_config 
FOR EACH ROW
EXECUTE FUNCTION create_trg_set_table_key();

-- CREATE TRIGGER trg_set_table_name_key
-- BEFORE INSERT ON table_name
-- FOR EACH ROW
-- EXECUTE FUNCTION generate_key_id();

--------------------------------------------------------------------------------------------------------------------------------------------------------


-- ============================================
-- GENERIC TRIGGER FUNCTIONS
-- ============================================

-- 3. Function หลักสำหรับสร้าง child ID

-- DROP FUNCTION generate_child_id();

CREATE OR REPLACE FUNCTION generate_child_id()
 RETURNS trigger
 LANGUAGE plpgsql
AS $function$
DECLARE
    config_rec RECORD;
    next_runno INTEGER;
    formatted_runno VARCHAR;
    new_child_id VARCHAR(100);
    parent_id_value VARCHAR(50);
    child_id_value VARCHAR(100);
	format_str TEXT;
	new_jsonb JSONB;
	sql_query TEXT;
BEGIN
    -- ดึงการตั้งค่าสำหรับตารางนี้
    SELECT * INTO config_rec
    FROM key_config_child
    WHERE child_table = TG_TABLE_NAME AND active = TRUE;
--	RAISE NOTICE 'Config loaded: %', row_to_json(config_rec);
    
    IF NOT FOUND THEN
        RAISE EXCEPTION 'No active configuration found for table: %', TG_TABLE_NAME;
    END IF;
    
    -- ดึงค่า parent_id และ child_id จาก NEW record
	format_str := FORMAT('SELECT ($1).%I, ($1).%I', 
	                     config_rec.child_key_column, 
	                     config_rec.child_parent_key_column);
	EXECUTE format_str USING NEW INTO child_id_value, parent_id_value;    

--	RAISE NOTICE 'NEW: %', row_to_json(NEW);
--	RAISE NOTICE 'child_id: %', child_id_value;
--	RAISE NOTICE 'parent_id: %', parent_id_value;
   	RAISE NOTICE 'Generate key for ''%''.', TG_TABLE_NAME;
    
    -- ถ้าไม่มี child_id ให้สร้างใหม่
    IF child_id_value IS NOT NULL OR child_id_value != '' THEN
        RAISE NOTICE 'ID already exists on ''%'': %', config_rec.child_key_column, child_id_value;
        RETURN NEW;
    END IF;

	RAISE NOTICE '''%'': %', TG_TABLE_NAME, row_to_json(NEW);

    -- ตรวจสอบว่าสามารถเพิ่ม child ได้หรือไม่
    IF NOT can_add_child_record(config_rec.parent_table, parent_id_value, config_rec) THEN
        RAISE EXCEPTION 'Cannot add child record. Parent status does not allow new children or parent does not exist.';
    END IF;
    
    -- Format runno ตามการตั้งค่า (คำนวณล่วงหน้า)
    -- สำหรับ INSERT ใหม่ ใช้ runno = 1
    formatted_runno := LPAD('1', config_rec.runno_size, '0');
    new_child_id := parent_id_value || config_rec.separator || formatted_runno;

    -- เพิ่ม runno หรือสร้างใหม่
    INSERT INTO key_parent_tracker (parent_table, parent_id, current_runno, last_key)
    VALUES (config_rec.parent_table, parent_id_value, 1, new_child_id)
    ON CONFLICT (parent_table, parent_id)
    DO UPDATE SET
        current_runno = key_parent_tracker.current_runno + 1,
        last_key = parent_id_value || config_rec.separator || LPAD((key_parent_tracker.current_runno + 1)::TEXT, config_rec.runno_size, '0'),
        updated_at = CURRENT_TIMESTAMP
    RETURNING current_runno, last_key INTO next_runno, new_child_id;

--    RAISE NOTICE 'formatted_runno: %', LPAD(next_runno::TEXT, config_rec.runno_size, '0');
--    RAISE NOTICE 'new_child_id: %', new_child_id;
--    RAISE NOTICE 'NEW: %', row_to_json(NEW);

    -- Convert NEW to JSONB
    new_jsonb := to_jsonb(NEW);
--    RAISE NOTICE 'New JSON: %', new_jsonb;

    -- Update new key value to JSONB
    new_jsonb := jsonb_set(new_jsonb, ARRAY[config_rec.child_key_column], to_jsonb(new_child_id));
    
    -- Create dynamic SQL with TG_TABLE_NAME
    sql_query := format('SELECT * FROM jsonb_populate_record(null::%I, $1)', TG_TABLE_NAME);
    
    -- Execute and store to NEW
    EXECUTE sql_query USING new_jsonb INTO NEW;

--    EXECUTE format('SELECT ($1).%I', config_rec.child_key_column) 
--    USING NEW
--    INTO child_id_value;
    RAISE NOTICE 'Key Column ''%'': %', config_rec.child_key_column, new_child_id;
	RAISE NOTICE '''%'': %', TG_TABLE_NAME, row_to_json(NEW);

    RETURN NEW;
END;
$function$
;

--------------------------------------------------------------------------------------------------------------------------------------------------------

-- 4. Function ตรวจสอบว่าสามารถเพิ่ม child ได้หรือไม่

-- DROP FUNCTION can_add_child_record(varchar, varchar, record);

CREATE OR REPLACE FUNCTION can_add_child_record(p_parent_table character varying, p_parent_id character varying, p_config record)
 RETURNS boolean
 LANGUAGE plpgsql
AS $function$
DECLARE
    parent_status VARCHAR(50);
    sql_query TEXT;
BEGIN
    -- ถ้าไม่มีการตั้งค่า status ให้ return true
    IF p_config.status_column IS NULL OR p_config.allowed_statuses IS NULL THEN
        RETURN TRUE;
    END IF;
--	RAISE NOTICE 'Parameter Config loaded: %', row_to_json(p_config);
    
    -- สร้าง query เพื่อดึงสถานะ
    sql_query := format('SELECT %I FROM %I WHERE %I = $1', 
                        p_config.status_column, 
                        p_parent_table, 
                        p_config.parent_key_column);
    
    -- Execute query
    EXECUTE sql_query USING p_parent_id INTO parent_status;
    
    -- ถ้าไม่พบ parent
    IF parent_status IS NULL THEN
        RETURN FALSE;
    END IF;
    
    -- ตรวจสอบว่าสถานะอนุญาตหรือไม่
    RETURN parent_status = ANY(p_config.allowed_statuses);
END;
$function$
;

--------------------------------------------------------------------------------------------------------------------------------------------------------

-- 5. Function สำหรับทำความสะอาด runno tracker

-- DROP FUNCTION cleanup_key_parent_tracker();

CREATE OR REPLACE FUNCTION cleanup_key_parent_tracker()
 RETURNS trigger
 LANGUAGE plpgsql
AS $function$
DECLARE
    config_rec RECORD;
    old_status VARCHAR(50);
    new_status VARCHAR(50);
    parent_id_value VARCHAR(50);
	format_str TEXT;
BEGIN
    -- ดึงการตั้งค่าสำหรับตารางนี้
    SELECT * INTO config_rec
    FROM key_config_child
    WHERE parent_table = TG_TABLE_NAME AND active = TRUE;
    
    IF NOT FOUND THEN
        RETURN NEW;
    END IF;

    -- ถ้าไม่มีการตั้งค่า cleanup ให้ข้าม
    IF config_rec.cleanup_statuses IS NULL THEN
        RETURN NEW;
    END IF;

    -- ดึงค่า parent_id และ status
	format_str := FORMAT('SELECT ($1).%I, ($1).%I, ($2).%I', 
	                     config_rec.parent_key_column, 
	                     config_rec.status_column, 
	                     config_rec.status_column);
	
	EXECUTE format_str USING NEW, OLD INTO parent_id_value, new_status, old_status;    

    -- ลบ runno tracker เมื่อเปลี่ยนสถานะไปเป็น cleanup status
    IF new_status = ANY(config_rec.cleanup_statuses) AND old_status != new_status THEN
        DELETE FROM key_parent_tracker 
        WHERE parent_table = config_rec.parent_table AND parent_id = parent_id_value;
    END IF;

    RETURN NEW;
END;
$function$
;

--------------------------------------------------------------------------------------------------------------------------------------------------------    

-- ============================================
-- UTILITY FUNCTIONS
-- ============================================

-- 6. Function สำหรับเพิ่มการตั้งค่าตาราง parent-child
-- DROP FUNCTION add_key_config_child(varchar, varchar, varchar, varchar, varchar, int4, varchar, varchar, _text, _text);

CREATE OR REPLACE FUNCTION add_key_config_child(
    p_parent_table VARCHAR,
    p_child_table VARCHAR,
    p_parent_key_column VARCHAR,
    p_child_key_column VARCHAR,
    p_child_parent_key_column VARCHAR,
    p_runno_size INT4 DEFAULT 3,
    p_separator VARCHAR DEFAULT '-',
    p_status_column VARCHAR DEFAULT NULL,
    p_allowed_statuses TEXT[] DEFAULT NULL,
    p_cleanup_statuses TEXT[] DEFAULT NULL
) RETURNS VOID AS $$
BEGIN
    INSERT INTO key_config_child (
        parent_table, child_table, parent_key_column, child_key_column, 
        child_parent_key_column, runno_size, separator, status_column,
        allowed_statuses, cleanup_statuses
    ) VALUES (
        p_parent_table, p_child_table, p_parent_key_column, p_child_key_column,
        p_child_parent_key_column, p_runno_size, p_separator, p_status_column,
        p_allowed_statuses, p_cleanup_statuses
    );
END;
$$ LANGUAGE plpgsql;

--------------------------------------------------------------------------------------------------------------------------------------------------------    

-- 7. Function สำหรับสร้าง trigger อัตโนมัติ

-- DROP FUNCTION create_trg_parent_child();

CREATE OR REPLACE FUNCTION create_trg_parent_child()
 RETURNS trigger
 LANGUAGE plpgsql
AS $function$
DECLARE
    child_trigger_name VARCHAR;
    parent_trigger_name VARCHAR;
BEGIN
    -- Verify trigger operation
    IF TG_OP = 'INSERT' OR TG_OP = 'UPDATE' THEN
	    -- สร้างชื่อ trigger
	    child_trigger_name := 'trg_generate_' || NEW.child_table || '_id';
	    parent_trigger_name := 'trg_cleanup_' || NEW.parent_table || '_runno';

        -- สร้าง trigger สำหรับ child table
        EXECUTE format('
            CREATE OR REPLACE TRIGGER %I
            BEFORE INSERT ON %I
            FOR EACH ROW
            EXECUTE FUNCTION generate_child_id()', 
            child_trigger_name, NEW.child_table);
        
        -- สร้าง trigger สำหรับ parent table
        EXECUTE format('
            CREATE OR REPLACE TRIGGER %I
            AFTER UPDATE ON %I
            FOR EACH ROW
            EXECUTE FUNCTION cleanup_key_parent_tracker()', 
            parent_trigger_name, NEW.parent_table);
            
        RAISE NOTICE 'Triggers created: % and %', child_trigger_name, parent_trigger_name;
    ELSIF TG_OP = 'DELETE' THEN
	    -- สร้างชื่อ trigger
	    child_trigger_name := 'trg_generate_' || OLD.child_table || '_id';
	    parent_trigger_name := 'trg_cleanup_' || OLD.parent_table || '_runno';

        -- ลบ trigger เดิมถ้ามี
        EXECUTE format('DROP TRIGGER IF EXISTS %I ON %I', child_trigger_name, OLD.child_table );
        EXECUTE format('DROP TRIGGER IF EXISTS %I ON %I', parent_trigger_name, OLD.parent_table);
        
		RAISE NOTICE 'Triggers deleted: % and %', child_trigger_name, parent_trigger_name;
    END IF;

    RETURN NEW;
END;
$function$
;

CREATE OR REPLACE TRIGGER trg_set_parent_child_table
AFTER INSERT OR UPDATE OR DELETE ON key_config_child 
FOR EACH ROW
EXECUTE FUNCTION create_trg_parent_child();


---------------------------------------------------------------------------------------------------------------------------

-- ============================================
-- Utility Functions สำหรับการจัดการ
-- ============================================

-- ดูการตั้งค่าปัจจุบัน
CREATE OR REPLACE FUNCTION show_key_config_childs()
RETURNS TABLE(
    config_name TEXT,
    parent_table VARCHAR(50),
    child_table VARCHAR(50),
    id_format TEXT,
    status_control TEXT
) AS $$
BEGIN
    RETURN QUERY
    SELECT 
        (pc.parent_table || ' -> ' || pc.child_table) as config_name,
        pc.parent_table,
        pc.child_table,
        (pc.parent_key_column || pc.separator || LPAD('0', pc.runno_size, '0')) as id_format,
        CASE 
            WHEN pc.status_column IS NOT NULL THEN
                'Status: ' || pc.status_column || ' (Allow: ' || array_to_string(pc.allowed_statuses, ',') || ')'
            ELSE 'No Status Control'
        END as status_control
    FROM key_config_child pc
    WHERE pc.active = TRUE
    ORDER BY pc.parent_table, pc.child_table;
END;
$$ LANGUAGE plpgsql;
