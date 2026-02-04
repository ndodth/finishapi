# Product API

This document outlines the API endpoints for managing products.

---

## Get All Product Types

-   **URL:** `/api/Products/product-type`
-   **Method:** `GET`
-   **Description:** Retrieves a list of all available product types.
-   **Auth Required:** Yes
-   **Permissions:** `product:read`

### Success Response

-   **Code:** `200 OK`
-   **Content:** A JSON array of strings representing the product types.
    ```json
    [
        "Raw Material",
        "Finished Good",
        "Work In Progress",
        "Packaging",
        "Service"
    ]
    ```

### Error Response

-   **Code:** `401 Unauthorized`
    -   **Content:** Returned if the user is not authenticated.
-   **Code:** `403 Forbidden`
    -   **Content:** Returned if the user does not have the required `product:read` permission.
-   **Code:** `500 Internal Server Error`
    -   **Content:**
        ```json
        {
          "error": "An unexpected error occurred."
        }
        ```