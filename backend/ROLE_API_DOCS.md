# Role API Documentation

This document provides details about the API endpoints for managing roles in the system.

## Base URL

`http://localhost:5000/api`

## Authentication

All endpoints require a valid authentication token.

---

## 1. Get All Roles

Retrieves a paginated list of all roles.

-   **URL:** `/roles`
-   **Method:** `GET`
-   **Query Parameters:**
    -   `page` (optional, integer, default: 1): The page number to retrieve.
    -   `limit` (optional, integer, default: 10): The number of items per page.
    -   `keyword` (optional, string): A keyword to search for in role names or display names.
-   **Success Response (200 OK):**

    ```json
    {
        "data": [
            {
                "id": "63f8c2c3-5e1a-4b3a-8f6e-2d7c1b0e9a8d",
                "name": "admin",
                "displayName": "Administrator",
                "description": "System administrator with full access.",
                "systemRole": true,
                "active": true,
                "createdAt": "2025-11-13T10:00:00Z",
                "updatedAt": "2025-11-13T10:00:00Z"
            },
            {
                "id": "a1b2c3d4-e5f6-7890-1234-567890abcdef",
                "name": "user",
                "displayName": "Standard User",
                "description": "Regular user with basic permissions.",
                "systemRole": false,
                "active": true,
                "createdAt": "2025-11-13T10:05:00Z",
                "updatedAt": "2025-11-13T10:05:00Z"
            }
        ],
        "pagination": {
            "currentPage": 1,
            "totalPages": 5,
            "pageSize": 10,
            "totalCount": 50
        }
    }
    ```

---

## 2. Get Role by ID

Retrieves a specific role by its unique identifier.

-   **URL:** `/roles/{id}`
-   **Method:** `GET`
-   **URL Parameters:**
    -   `id` (required, string): The ID of the role.
-   **Success Response (200 OK):**

    ```json
    {
        "data": {
            "id": "63f8c2c3-5e1a-4b3a-8f6e-2d7c1b0e9a8d",
            "name": "admin",
            "displayName": "Administrator",
            "description": "System administrator with full access.",
            "systemRole": true,
            "active": true,
            "createdAt": "2025-11-13T10:00:00Z",
            "updatedAt": "2025-11-13T10:00:00Z"
        }
    }
    ```

-   **Error Response (404 Not Found):**

    If a role with the specified ID does not exist.

---

## 3. Create a New Role

Creates a new role.

-   **URL:** `/roles`
-   **Method:** `POST`
-   **Request Body:**

    ```json
    {
        "name": "new_role",
        "displayName": "New Role",
        "description": "A description for the new role.",
        "systemRole": false
    }
    ```

-   **Request Body Fields:**
    -   `name` (required, string, max 100 chars): The internal name of the role.
    -   `displayName` (required, string, max 128 chars): The user-facing name of the role.
    -   `description` (optional, string, max 256 chars): A description of the role.
    -   `systemRole` (boolean, default: `false`): Indicates if the role is a system role.

-   **Success Response (201 Created):**

    Returns the newly created role object, including its generated ID and timestamps.

    ```json
    {
        "id": "b4e3f2a1-c8d7-4b6a-9e5f-1a2b3c4d5e6f",
        "name": "new_role",
        "displayName": "New Role",
        "description": "A description for the new role.",
        "systemRole": false,
        "active": true,
        "createdAt": "2025-11-13T11:00:00Z",
        "updatedAt": "2025-11-13T11:00:00Z"
    }
    ```

---

## 4. Update an Existing Role

Updates the details of an existing role.

-   **URL:** `/roles/{id}`
-   **Method:** `PUT`
-   **URL Parameters:**
    -   `id` (required, string): The ID of the role to update.
-   **Request Body:**

    Provide only the fields you want to update.

    ```json
    {
        "displayName": "Updated Role Name",
        "active": false
    }
    ```

-   **Request Body Fields:**
    -   `name` (optional, string, max 100 chars): The internal name of the role.
    -   `displayName` (optional, string, max 128 chars): The user-facing name of the role.
    -   `description` (optional, string, max 256 chars): A description of the role.
    -   `systemRole` (optional, boolean): Indicates if the role is a system role.
    -   `active` (optional, boolean): Sets the role's active status.

-   **Success Response (200 OK):**

    Returns the updated role object.

    ```json
    {
        "data": {
            "id": "b4e3f2a1-c8d7-4b6a-9e5f-1a2b3c4d5e6f",
            "name": "new_role",
            "displayName": "Updated Role Name",
            "description": "A description for the new role.",
            "systemRole": false,
            "active": false,
            "createdAt": "2025-11-13T11:00:00Z",
            "updatedAt": "2025-11-13T11:05:00Z"
        }
    }
    ```

-   **Error Response (404 Not Found):**

    If a role with the specified ID does not exist.

---

## 5. Delete a Role

Deletes a role by its ID.

-   **URL:** `/roles/{id}`
-   **Method:** `DELETE`
-   **URL Parameters:**
    -   `id` (required, string): The ID of the role to delete.
-   **Success Response (204 No Content):**

    An empty response indicating successful deletion.

-   **Error Response (404 Not Found):**

    If a role with the specified ID does not exist.
