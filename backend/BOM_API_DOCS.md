# BOM (Bill of Materials) API Documentation

This document provides details on the API endpoints available for the BOM module.

---

## 1. Get BOM by Product SKU

Retrieves a list of Bill of Materials records associated with a specific product SKU and status.

- **Method:** `GET`
- **Endpoint:** `/api/bom`
- **Query Parameters:**
  - `productSkuId` (string, required): The identifier of the parent product SKU.
  - `status` (string, required): The status of the BOM to filter by (e.g., "ACTIVE", "DRAFT").

- **Success Response (200 OK):**

  Returns a JSON object containing the list of BOMs.

  **Example Response Body:**
  ```json
  {
    "status": "success",
    "data": [
      {
        "id": "bom-001",
        "status": "ACTIVE",
        "effectiveDate": "2025-01-01T00:00:00Z",
        "expireDate": null,
        "bomType": "PRODUCTION",
        "note": "Standard BOM for Product A",
        "bomLines": [
          {
            "id": "line-001",
            "materialId": "mat-001",
            "materialName": {
              "en": "Raw Material X",
              "th": "วัตถุดิบ X"
            },
            "uomId": "uom-kg",
            "uomName": "Kilogram",
            "quantity": 10.5,
            "seq": 1,
            "scrapFactor": 0.05,
            "note": "Handle with care"
          },
          {
            "id": "line-002",
            "materialId": "mat-002",
            "materialName": {
              "en": "Raw Material Y",
              "th": "วัตถุดิบ Y"
            },
            "uomId": "uom-pcs",
            "uomName": "Pieces",
            "quantity": 2,
            "seq": 2,
            "scrapFactor": 0,
            "note": null
          }
        ]
      }
    ]
  }
  ```

---

## 2. Save BOM

Creates a new BOM or updates an existing one. The user performing the action is identified from the authentication token.

- **Method:** `PUT`
- **Endpoint:** `/api/bom`

- **Request Body:**

  A JSON object representing the BOM to be saved. The `id` in the `bomLines` can be an existing ID for updates or empty for new lines.

  **Example Request Body:**
  ```json
  {
    "id": "sku-parent-001",
    "name": {
      "en": "BOM for Finished Good",
      "th": "BOM สำหรับสินค้าสำเร็จรูป"
    },
    "bomLines": [
      {
        "id": "", // Empty for new line
        "materialId": "mat-003",
        "uomId": "uom-m",
        "quantity": 5.2,
        "seq": 1,
        "scrapFactor": 0.1,
        "note": "New material"
      },
      {
        "id": "line-existing-005", // Existing ID to update
        "materialId": "mat-004",
        "uomId": "uom-l",
        "quantity": 1.5,
        "seq": 2,
        "scrapFactor": 0,
        "note": "Updated quantity"
      }
    ],
    "bomType": "PRODUCTION"
  }
  ```

- **Success Response (200 OK):**

  Returns a simple success status.

  **Example Response Body:**
  ```json
  {
    "status": "success"
  }
  ```

- **Error Responses:**
  - `400 Bad Request`: If the request body is invalid or missing required fields.
  - `401 Unauthorized`: If the user is not authenticated.
