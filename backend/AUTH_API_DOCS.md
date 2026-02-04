# Auth API Documentation

This document provides documentation for the API endpoints managed by `AuthController`.

## Base Path
`api/Auth`

---

## Endpoints

### 1. User Login
- **Method:** `POST`
- **Path:** `/login`
- **Description:** Authenticates a user and returns access and refresh tokens.
- **Request Body:** `LoginDto`
  ```json
  {
    "loginKey": "string (Required)",
    "password": "string (Required)",
    "deviceInfo": "string (Optional)"
  }
  ```
- **Validation Rules:**
  - `loginKey`: This field is required. Can be a username or an email.
  - `password`: This field is required.
- **Responses:**
  - `200 OK`: Returns the authentication result (tokens, user info).
  - `400 Bad Request`: If client information is invalid or the request is malformed.
  - `401 Unauthorized`: If login credentials are correct.

### 2. User Registration
- **Method:** `POST`
- **Path:** `/register`
- **Description:** Registers a new user.
- **Request Body:** `RegisterDto`
  ```json
  {
    "username": "string (Required)",
    "email": "string (Required)",
    "password": "string (Required)",
    "confirmPassword": "string (Required)",
    "firstName": "string (Optional)",
    "lastName": "string (Optional)",
    "phone": "string (Optional)"
  }
  ```
- **Validation Rules:**
  - `username`: 
    - Must be between 3 and 64 characters.
    - Must start with a letter.
    - Can only contain letters, numbers, and underscores.
  - `email`:
    - Must be a valid email format.
    - Cannot exceed 256 characters.
  - `password`:
    - Must be at least 8 characters long.
    - Must contain at least one uppercase letter, one lowercase letter, one number, and one special character.
  - `confirmPassword`:
    - Must match the `password` field.
  - `firstName`:
    - Cannot exceed 128 characters.
  - `lastName`:
    - Cannot exceed 128 characters.
  - `phone`:
    - Must be a valid phone number format.
    - Cannot exceed 20 characters.
- **Responses:**
  - `200 OK`: Returns the registration result.
  - `400 Bad Request`: If client information is invalid or registration fails (e.g., validation errors).

### 3. User Logout
- **Method:** `POST`
- **Path:** `/logout`
- **Description:** Logs out the user by invalidating the refresh token.
- **Request Body:** `LogoutRequestDto`
  ```json
  {
    "refreshToken": "string",
    "userId": "string"
  }
  ```
- **Responses:**
  - `200 OK`: Logout was successful.
  - `400 Bad Request`: If the request is invalid.

### 4. Refresh Token
- **Method:** `POST`
- **Path:** `/refresh`
- **Description:** Issues a new access token using a valid refresh token.
- **Request Body:** `RefreshTokenRequestDto`
  ```json
  {
    "refreshToken": "string"
  }
  ```
- **Responses:**
  - `200 OK`: Returns a new set of tokens.
  - `400 Bad Request`: If the refresh token is invalid or expired.

### 5. Change Password
- **Method:** `POST`
- **Path:** `/change-password`
- **Description:** Allows a user to change their password.
- **Request Body:** `ChangePasswordDto`
  ```json
  {
    "userId": "string (Required)",
    "currentPassword": "string (Required)",
    "newPassword": "string (Required)",
    "confirmNewPassword": "string (Required)"
  }
  ```
- **Validation Rules:**
  - `userId`, `currentPassword`: These fields are required.
  - `newPassword`:
    - Must be at least 8 characters long.
    - Must contain at least one uppercase letter, one lowercase letter, one number, and one special character.
  - `confirmNewPassword`:
    - Must match the `newPassword` field.
- **Responses:**
  - `200 OK`: Password changed successfully.
  - `400 Bad Request`: If passwords don't match or the current password is incorrect.

### 6. Update User Profile
- **Method:** `PATCH`
- **Path:** `users/{userId}/profile`
- **Description:** Updates a user's profile information.
- **URL Parameters:**
  - `userId` (string): The ID of the user to update.
- **Request Body:** `UpdateProfileDto`
  ```json
  {
    "email": "string (Required)",
    "firstName": "string (Optional)",
    "lastName": "string (Optional)",
    "phone": "string (Optional)"
  }
  ```
- **Validation Rules:**
  - `email`:
    - This field is required.
    - Must be a valid email format.
    - Cannot exceed 256 characters.
  - `firstName`:
    - Cannot exceed 128 characters.
  - `lastName`:
    - Cannot exceed 128 characters.
  - `phone`:
    - Must be a valid phone number format.
    - Cannot exceed 20 characters.
- **Responses:**
  - `200 OK`: Returns the updated user profile.
  - `400 Bad Request`: If the update fails.

### 7. Update User Theme
- **Method:** `PATCH`
- **Path:** `users/{userId}/theme`
- **Description:** Updates a user's theme preference.
- **URL Parameters:**
  - `userId` (string): The ID of the user.
- **Request Body:** `UpdateThemeDto`
  ```json
  {
    "themePreference": "string"
  }
  ```
- **Responses:**
  - `200 OK`: Returns the updated theme preference.
  - `400 Bad Request`: If the update fails.

### 8. Forgot Password
- **Method:** `POST`
- **Path:** `/forgot-password`
- **Description:** Initiates the password reset process by sending an email.
- **Request Body:** `ForgotPasswordDto`
  ```json
  {
    "email": "string (Required)"
  }
  ```
- **Validation Rules:**
  - `email`:
    - This field is required.
    - Must be a valid email format.
    - Cannot exceed 256 characters.
- **Responses:**
  - `200 OK`: A confirmation message is always returned to prevent email enumeration.

### 9. Reset Password
- **Method:** `POST`
- **Path:** `/reset-password`
- **Description:** Resets the user's password using a token from the forgot password email.
- **Request Body:** `ResetPasswordDto`
  ```json
  {
    "token": "string (Required)",
    "newPassword": "string (Required)",
    "confirmPassword": "string (Required)"
  }
  ```
- **Validation Rules:**
  - `token`: This field is required.
  - `newPassword`:
    - Must be at least 8 characters long.
    - Must contain at least one uppercase letter, one lowercase letter, one number, and one special character.
  - `confirmPassword`:
    - Must match the `newPassword` field.
- **Responses:**
  - `200 OK`: Password has been reset successfully. Please login with your new password.
  - `400 Bad Request`: If the token is invalid or passwords do not match.

### 10. Get User By ID
- **Method:** `GET`
- **Path:** `users/{userId}`
- **Description:** Retrieves a user's details by their ID.
- **URL Parameters:**
  - `userId` (string): The ID of the user.
- **Responses:**
  - `200 OK`: Returns the user object.
  - `404 Not Found`: If the user is not found.

### 11. Get User Permissions
- **Method:** `GET`
- **Path:** `users/{userId}/permissions`
- **Description:** Retrieves all permissions for a specific user.
- **URL Parameters:**
  - `userId` (string): The ID of the user.
- **Responses:**
  - `200 OK`: Returns a list of permissions.

### 12. Get User Roles
- **Method:** `GET`
- **Path:** `users/{userId}/roles`
- **Description:** Retrieves all roles assigned to a specific user.
- **URL Parameters:**
  - `userId` (string): The ID of the user.
- **Responses:**
  - `200 OK`: Returns a list of roles.

### 13. Check Permission
- **Method:** `POST`
- **Path:** `/check-permission`
- **Description:** Checks if a user has a specific permission.
- **Request Body:** `CheckPermissionDto`
  ```json
  {
    "userId": "string",
    "resource": "string",
    "action": "string"
  }
  ```
- **Responses:**
  - `200 OK`: Returns a boolean indicating if the user has permission.

### 14. Get User Login Sessions
- **Method:** `GET`
- **Path:** `users/{userId}/sessions`
- **Description:** Retrieves the login session history for a user.
- **URL Parameters:**
  - `userId` (string): The ID of the user.
- **Responses:**
  - `200 OK`: Returns a list of login sessions.

### 15. Get All Permissions
- **Method:** `GET`
- **Path:** `/permissions`
- **Description:** Retrieves a paginated list of all available permissions, with an option to filter by a keyword.
- **Query Parameters:**
  - `page` (int, optional, default: 1): The page number for pagination.
  - `limit` (int, optional, default: 0): The number of items per page. If 0, all items are returned.
  - `keyword` (string, optional): A keyword to search for in the permissions.
- **Responses:**
  - `200 OK`: Returns the list of permissions.
