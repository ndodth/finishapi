# Supplier API Documentation

This document provides documentation for the Supplier API endpoints.

## Base Path: `/api/suppliers`

---

## 1. Suppliers

### 1.1. Get Supplier by ID

-   **Method:** `GET`
-   **Route:** `/{id}`
-   **Description:** Retrieves a single supplier by its unique ID.
-   **URL Parameters:**
    -   `id` (string, required): The ID of the supplier.
-   **Query Parameters:**
    -   `includeProducts` (boolean, optional): Set to `true` to include the list of associated products in the supplier response.
-   **Success Response (200 OK):**
    ```json
    {
        "success": true,
        "supplier": {
            "id": "SUP-2025120001",
            "code": "S001",
            "name": { "en": "Supplier Name", "th": "ชื่อซัพพลายเออร์" },
            "contactPerson": "John Doe",
            "contactPhone": "0812345678",
            "contactEmail": "john.doe@example.com",
            "address": "123 Main St, Bangkok",
            "taxId": "1234567890123",
            "paymentTerms": "NET 30",
            "currency": "THB",
            "notes": "Preferred supplier",
            "rating": 5,
            "active": true,
            "createdAt": "2025-12-10T10:00:00Z",
            "updatedAt": "2025-12-10T10:00:00Z",
            "createdBy": "USR-2025120001",
            "updatedBy": "USR-2025120001",
            "supplierProduct": []
        }
    }
    ```
-   **Error Responses:**
    -   `404 Not Found`: If the supplier with the specified ID does not exist.
    -   `500 Internal Server Error`: For any other server-side errors.

### 1.2. Get Suppliers (Paginated)

-   **Method:** `GET`
-   **Route:** `/paged`
-   **Description:** Retrieves a paginated list of suppliers, with options for searching and filtering.
-   **Query Parameters:**
    -   `pageNumber` (integer, optional): The page number to retrieve. Default is `1`.
    -   `pageSize` (integer, optional): The number of items per page. Default is `10`.
    -   `searchTerm` (string, optional): A term to search for in the supplier's code and name.
    -   `activeOnly` (boolean, optional): Set to `true` to retrieve only active suppliers.
    -   `locale` (string, optional): The language for sorting (`th` or `en`). Default is `th`.
-   **Success Response (200 OK):**
    ```json
    {
        "success": true,
        "message": null,
        "suppliers": [
            {
                "id": "SUP-2025120001",
                "code": "S001",
                "name": { "en": "Supplier Name", "th": "ชื่อซัพพลายเออร์" },
                "active": true,
                "..." : "..."
            }
        ],
        "totalCount": 1,
        "pageNumber": 1,
        "pageSize": 10,
        "totalPages": 1,
        "hasNextPage": false,
        "hasPreviousPage": false
    }
    ```
-   **Error Responses:**
    -   `500 Internal Server Error`.

### 1.3. Create Supplier

-   **Method:** `POST`
-   **Route:** `/`
-   **Description:** Creates a new supplier and can associate products at the same time.
-   **Request Body (`CreateSupplierDto`):**
    ```json
    {
        "code": "S002",
        "name": { "en": "New Supplier", "th": "ซัพพลายเออร์ใหม่" },
        "contactPerson": "Jane Smith",
        "currency": "THB",
        "supplierProducts": [
            {
                "productSkuId": "SKU-001",
                "uomId": "UOM-00001",
                "price": 150.00,
                "currency": "THB",
                "leadTimeDays": 7,
                "minOrderQty": 10,
                "isPreferred": true,
                "supplierProductCode": "SP-SKU001",
                "supplierProductName": { "en": "Supplier's Name for SKU-001", "th": "ชื่อสินค้า SKU-001 จากซัพพลายเออร์" },
                "notes": "First item"
            }
        ]
    }
    ```
-   **Success Response (201 Created):**
    -   Returns the newly created supplier object with status `201 Created`.
-   **Error Responses:**
    -   `400 Bad Request`: If the request body is invalid or a supplier with the same code already exists.
    -   `500 Internal Server Error`.

### 1.4. Update Supplier

-   **Method:** `PUT`
-   **Route:** `/{id}`
-   **Description:** Updates an existing supplier.
-   **URL Parameters:**
    -   `id` (string, required): The ID of the supplier to update.
-   **Request Body (`UpdateSupplierDto`):**
    ```json
    {
        "id": "SUP-2025120001",
        "code": "S001-updated",
        "name": { "en": "Updated Name", "th": "ชื่อที่อัปเดต" },
        "active": true,
        "productSkuIds": [],
        "supplierProducts": [
            {
                "productSkuId": "SKU-003",
                "uomId": "UOM-00002",
                "price": 200.00,
                "isPreferred": false
            }
        ]
    }
    ```
-   **Success Response (200 OK):**
    -   Returns the updated supplier object.
-   **Error Responses:**
    -   `400 Bad Request`: If the request is invalid.
    -   `404 Not Found`: If the supplier is not found.
    -   `500 Internal Server Error`.

### 1.5. Delete Supplier

-   **Method:** `DELETE`
-   **Route:** `/{id}`
-   **Description:** Deletes a supplier by marking it as inactive. This is a soft delete.
-   **URL Parameters:**
    -   `id` (string, required): The ID of the supplier to delete.
-   **Success Response (200 OK):**
    ```json
    {
        "success": true,
        "message": "Supplier deleted successfully"
    }
    ```
-   **Error Responses:**
    -   `404 Not Found`: If the supplier is not found.
    -   `500 Internal Server Error`.

---

## 2. Supplier Products

### 2.1. Get Supplier Products

-   **Method:** `GET`
-   **Route:** `/{supplierId}/products`
-   **Description:** Retrieves a list of products associated with a specific supplier.
-   **URL Parameters:**
    -   `supplierId` (string, required): The ID of the supplier.
-   **Query Parameters:**
     -   `activeOnly` (boolean, optional): Set to `true` to retrieve only active supplier products.
     -   `keyword` (string, optional): A search term to filter products by code or name.
     -   `limit` (integer, optional): The number of items per page for pagination.
     -   `page` (integer, optional): The page number to retrieve. Default is `1`.
     -   `lang` (string, optional): The language for sorting (`th` or `en`). Default is `th`.
-   **Success Response (200 OK):**
    ```json
    {
        "success": true,
        "pagination": { "totalCount": 1, "page": 1, "limit": 10, "totalPages": 1 },
        "data": [
            {
                "id": "SP-2025120001",
                "supplierId": "SUP-2025120001",
                "productId": "SKU-001",
                "productCode": "PROD001",
                "productName": { "en": "Product A", "th": "สินค้า A" },
                "supplierProductCode": "SPCODE001",
                "supplierProductName": "Supplier Product A",
                "uomId": "UOM-00001",
                "uomCode": "PCS",
                "uomName": { "en": "Pieces", "th": "ชิ้น" },
                "price": 100.50,
                "currency": "THB",
                "active": true,
                "notes": "Some notes here"
            }
        ]
    }
    ```
-   **Error Responses:**
    -   `500 Internal Server Error`.

### 2.2. Get Supplier Product by ID

-   **Method:** `GET`
-   **Route:** `/supplier-product/{id}`
-   **Description:** Retrieves a single supplier product by its unique ID.
-   **URL Parameters:**
    -   `id` (string, required): The ID of the supplier product.
-   **Success Response (200 OK):**
    ```json
    {
        "success": true,
        "data": {
            "id": "SP-2025120001",
            "supplierId": "SUP-2025120001",
            "productId": "SKU-001",
            "productCode": "PROD001",
            "productName": { "en": "Product A", "th": "สินค้า A" },
            "supplierProductCode": "SPCODE001",
            "supplierProductName": { "en": "Supplier Product A", "th": "สินค้า A จากซัพพลายเออร์" },
            "uomId": "UOM-00001",
            "uomCode": "PCS",
            "uomName": { "en": "Pieces", "th": "ชิ้น" },
            "price": 100.50,
            "currency": "THB",
            "active": true,
            "notes": "Some notes here"
        }
    }
    ```
-   **Error Responses:**
    -   `404 Not Found`.

### 2.3. Create Supplier Product

-   **Method:** `POST`
-   **Route:** `/{supplierId}/products`
-   **Description:** Associates a product with a supplier, including pricing and other details.
-   **URL Parameters:**
    -   `supplierId` (string, required): The ID of the supplier.
-   **Request Body (`CreateSupplierProductDto`):**
    ```json
    {
        "supplierId": "SUP-2025120001",
        "productSkuId": "SKU-001",
        "uomId": "UOM-00001",
        "price": 150.00,
        "currency": "THB",
        "leadTimeDays": 7,
        "minOrderQty": 10,
        "isPreferred": true,
        "supplierProductCode": "SP-SKU001",
        "supplierProductName": { "en": "Supplier's Name for SKU-001", "th": "ชื่อสินค้า SKU-001 จากซัพพลายเออร์" },
        "notes": "Note for this specific product"
    }
    ```
-   **Success Response (200 OK):**
    ```json
    {
        "success": true,
        "message": "Supplier product created successfully"
    }
    ```
-   **Error Responses:**
    -   `400 Bad Request`: If the request is invalid or the association already exists.
    -   `500 Internal Server Error`.

### 2.4. Update Supplier Product

-   **Method:** `PUT`
-   **Route:** `/supplier-product/{id}`
-   **Description:** Updates the details of a supplier product association.
-   **URL Parameters:**
    -   `id` (string, required): The ID of the supplier-product association to update.
-   **Request Body (`UpdateSupplierProductDto`):**
    ```json
    {
        "id": "SP-2025120001",
        "productSkuId": "SKU-001",
        "uomId": "UOM-00001",
        "price": 145.00,
        "active": true,
        "supplierProductCode": "SP-SKU001-MOD",
        "supplierProductName": { "en": "Modified Name", "th": "ชื่อที่แก้ไข" },
        "notes": "Updated notes"
    }
    ```
-   **Success Response (200 OK):**
    ```json
    {
        "success": true,
        "message": "Supplier product updated successfully"
    }
    ```
-   **Error Responses:**
    -   `500 Internal Server Error`.


### 2.5. Delete Supplier Product

-   **Method:** `DELETE`
-   **Route:** `/supplier-product/{id}`
-   **Description:** Removes a product association from a supplier.
-   **URL Parameters:**
    -   `id` (string, required): The ID of the supplier-product association to delete.
-   **Success Response (200 OK):**
    ```json
    {
        "success": true,
        "message": "Supplier product deleted successfully"
    }
    ```
-   **Error Responses:**
    -   `500 Internal Server Error`.
