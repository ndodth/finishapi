# User API Documentation

This document provides details on the API endpoints for managing users.

**Base URL:** `/api/users`

---

## Data Transfer Objects (DTOs)

### UserDto

Represents a user's data returned by the API.

```json
{
  "id": "8f9c1b2a-4b7e-4e7b-8b1a-9e8c7d6f5a4b",
  "username": "john.doe",
  "email": "john.doe@example.com",
  "firstName": "John",
  "lastName": "Doe",
  "phone": "123-456-7890",
  "active": true,
  "createdAt": "2025-11-12T10:00:00Z",
  "updatedAt": "2025-11-12T10:00:00Z",
  "roles": [
    {
      "id": "c1d2e3f4-a5b6-c7d8-e9f0-a1b2c3d4e5f6",
      "name": "Administrator"
    }
  ]
}
```

### CreateUserDto

Used for creating a new user.

```json
{
  "username": "jane.doe",
  "email": "jane.doe@example.com",
  "password": "aSecurePassword123",
  "firstName": "Jane",
  "lastName": "Doe",
  "phone": "098-765-4321",
  "active": true,
  "roleIds": ["c1d2e3f4-a5b6-c7d8-e9f0-a1b2c3d4e5f6"]
}
```
- `username`, `email`, `password` are required.
- `password` must be at least 8 characters long.

### UpdateUserDto

Used for updating an existing user. All fields are optional.

```json
{
  "email": "jane.d.doe@example.com",
  "firstName": "Jane",
  "lastName": "Dee",
  "phone": "111-222-3333",
  "active": false,
  "roleIds": []
}
```

### RegisterDto

Used for registering a new user.

```json
{
  "username": "new.user",
  "email": "new.user@example.com",
  "password": "newPassword!@#",
  "confirmPassword": "newPassword!@#",
  "firstName": "New",
  "lastName": "User",
  "phone": "123-456-7890"
}
```
- `username`, `email`, `password`, `confirmPassword` are required.
- `password` must be at least 8 characters long, contain at least one uppercase letter, one lowercase letter, one number, and one special character.
- `confirmPassword` must match `password`.

---

## Endpoints

### 1. Get All Users

-   **Method:** `GET`
-   **Path:** `/api/users`
-   **Description:** Retrieves a paginated list of all users.
-   **Query Parameters:**
    -   `page` (integer, optional, default: 1): The page number to retrieve.
    -   `limit` (integer, optional, default: 10): The number of users to retrieve per page.
-   **Responses:**
    -   `200 OK`: Returns a paginated list of `UserDto` objects.
        ```json
        {
          "data": [
            {
              "id": "8f9c1b2a-4b7e-4e7b-8b1a-9e8c7d6f5a4b",
              "username": "john.doe",
              "email": "john.doe@example.com",
              // ... other user properties
              "roles": []
            }
          ],
          "pagination": {
            "total_pages": 5,
            "page": 1,
            "limit": 10,
            "total_items": 50,
            "page_total_items": 10,
            "has_next": true,
            "has_previous": false
          }
        }
        ```

### 2. Get User by ID

-   **Method:** `GET`
-   **Path:** `/api/users/{id}`
-   **Description:** Retrieves a single user by their unique ID.
-   **URL Parameters:**
    -   `id` (string, required): The ID of the user to retrieve.
-   **Responses:**
    -   `200 OK`: Returns the `UserDto` object.
        ```json
        {
          "data": {
            "id": "8f9c1b2a-4b7e-4e7b-8b1a-9e8c7d6f5a4b",
            "username": "john.doe",
            // ... other user properties
            "roles": []
          }
        }
        ```
    -   `404 Not Found`: If a user with the specified ID does not exist.

### 3. Create User

-   **Method:** `POST`
-   **Path:** `/api/users`
-   **Description:** Creates a new user.
-   **Request Body:** `CreateUserDto`
    ```json
    {
      "username": "new.user",
      "email": "new.user@example.com",
      "password": "newPassword!@#",
      "firstName": "New",
      "lastName": "User",
      "roleIds": ["c1d2e3f4-a5b6-c7d8-e9f0-a1b2c3d4e5f6"]
    }
    ```
-   **Responses:**
    -   `201 Created`: Returns the newly created `UserDto` object and a `Location` header pointing to the new resource.
    -   `400 Bad Request`: If the request body is invalid (e.g., missing required fields, invalid email format).

### 4. Update User

-   **Method:** `PUT`
-   **Path:** `/api/users/{id}`
-   **Description:** Updates an existing user's information.
-   **URL Parameters:**
    -   `id` (string, required): The ID of the user to update.
-   **Request Body:** `UpdateUserDto`
    ```json
    {
      "firstName": "Johnathan",
      "phone": "555-555-5555"
    }
    ```
-   **Responses:**
    -   `200 OK`: Returns the updated `UserDto` object.
        ```json
        {
          "data": {
            "id": "8f9c1b2a-4b7e-4e7b-8b1a-9e8c7d6f5a4b",
            "username": "john.doe",
            "firstName": "Johnathan",
            "phone": "555-555-5555",
            // ... other properties
          }
        }
        ```
    -   `404 Not Found`: If a user with the specified ID does not exist.
    -   `400 Bad Request`: If the request body is invalid.

### 5. Delete User

-   **Method:** `DELETE`
-   **Path:** `/api/users/{id}`
-   **Description:** Deletes a user.
-   **URL Parameters:**
    -   `id` (string, required): The ID of the user to delete.
-   **Responses:**
    -   `204 No Content`: If the user was successfully deleted.
    -   `404 Not Found`: If a user with the specified ID does not exist.

---

## Auth Endpoints

**Base URL:** `/api/auth`

### 1. Register

-   **Method:** `POST`
-   **Path:** `/api/auth/register`
-   **Description:** Registers a new user and creates an initial user account.
-   **Request Body:** `RegisterDto`
    ```json
    {
      "username": "new.user",
      "email": "new.user@example.com",
      "password": "newPassword!@#",
      "confirmPassword": "newPassword!@#",
      "firstName": "New",
      "lastName": "User",
      "phone": "123-456-7890"
    }
    ```
-   **Responses:**
    -   `200 OK`: Returns the newly registered user's authentication tokens (e.g., access token, refresh token).
    -   `400 Bad Request`: If the request body is invalid (e.g., missing required fields, invalid email format, passwords do not match).