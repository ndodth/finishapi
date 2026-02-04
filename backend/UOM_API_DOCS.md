# UOM (Unit of Measure) API Documentation

This document provides details on the API endpoints available for the UOM module, which handles CRUD operations for units of measure.

---

## 1. Get All UOMs

Retrieves a list of all units of measure.

- **Method:** `GET`
- **Endpoint:** `/api/uoms`
- **Success Response (200 OK):**

  Returns a JSON object containing a list of all UOMs.

  **Example Response Body:**
  ```json
  {
    "success": true,
    "uoms": [
      {
        "id": "uom-kg",
        "code": "KG",
        "name": "Kilogram",
        "createdAt": "2025-11-26T10:00:00Z",
        "updatedAt": "2025-11-26T10:00:00Z"
      },
      {
        "id": "uom-pcs",
        "code": "PCS",
        "name": "Pieces",
        "createdAt": "2025-11-25T08:30:00Z",
        "updatedAt": null
      }
    ],
    "totalCount": 2
  }
  ```

---

## 2. Get UOM by ID

Retrieves a single unit of measure by its unique identifier.

- **Method:** `GET`
- **Endpoint:** `/api/uoms/{id}`
- **URL Parameters:**
  - `id` (string, required): The ID of the UOM to retrieve.

- **Success Response (200 OK):**

  Returns the requested UOM.

  **Example Response Body:**
  ```json
  {
    "success": true,
    "uom": {
      "id": "uom-kg",
      "code": "KG",
      "name": "Kilogram",
      "createdAt": "2025-11-26T10:00:00Z",
      "updatedAt": "2025-11-26T10:00:00Z"
    }
  }
  ```

- **Error Response (404 Not Found):**

  Returned if a UOM with the specified ID does not exist.

  ```json
  {
    "success": false,
    "message": "UOM with ID 'uom-invalid' not found"
  }
  ```

---

## 3. Create UOM

Creates a new unit of measure.

- **Method:** `POST`
- **Endpoint:** `/api/uoms`
- **Request Body:**

  A JSON object representing the new UOM.

  **Example Request Body:**
  ```json
  {
    "code": "M",
    "name": "Meter"
  }
  ```

- **Success Response (201 Created):**

  Returns the newly created UOM with its generated ID.

  **Example Response Body:**
  ```json
  {
    "success": true,
    "message": "UOM created successfully",
    "uom": {
      "id": "uom-m",
      "code": "M",
      "name": "Meter",
      "createdAt": "2025-11-26T12:00:00Z",
      "updatedAt": "2025-11-26T12:00:00Z"
    }
  }
  ```

- **Error Response (400 Bad Request):**

  Returned if the request body is invalid (e.g., duplicate code).

  ```json
  {
    "success": false,
    "message": "UOM with code 'M' already exists."
  }
  ```

---

## 4. Update UOM

Updates an existing unit of measure.

- **Method:** `PUT`
- **Endpoint:** `/api/uoms/{id}`
- **URL Parameters:**
  - `id` (string, required): The ID of the UOM to update.
- **Request Body:**

  A JSON object with the fields to update.

  **Example Request Body:**
  ```json
  {
    "code": "MTR",
    "name": "Metre"
  }
  ```

- **Success Response (200 OK):**

  Returns the updated UOM.

  **Example Response Body:**
  ```json
  {
    "success": true,
    "message": "UOM updated successfully",
    "uom": {
      "id": "uom-m",
      "code": "MTR",
      "name": "Metre",
      "createdAt": "2025-11-26T12:00:00Z",
      "updatedAt": "2025-11-26T12:05:00Z"
    }
  }
  ```

---

## 5. Delete UOM

Deletes a unit of measure by its unique identifier.

- **Method:** `DELETE`
- **Endpoint:** `/api/uoms/{id}`
- **URL Parameters:**
  - `id` (string, required): The ID of the UOM to delete.

- **Success Response (200 OK):**

  Returns a success message.

  **Example Response Body:**
  ```json
  {
    "success": true,
    "message": "UOM deleted successfully"
  }
  ```

- **Error Response (404 Not Found):**

  Returned if the UOM to be deleted does not exist.

  ```json
  {
    "success": false,
    "message": "UOM with ID 'uom-invalid' not found."
  }
  ```
