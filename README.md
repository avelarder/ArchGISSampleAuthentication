# ArcGIS Sample Authentication

This project demonstrates how to implement ArcGIS authentication in a .NET Core 8 Web API with user registration capabilities.

## Features

- ArcGIS token-based authentication
- **Public user sign-up endpoint for creating ArcGIS accounts**
- Custom authentication handler for validating ArcGIS tokens
- Login endpoint for obtaining tokens with username/password
- Secured API endpoints that require valid ArcGIS tokens
- Swagger UI with Bearer token support

## Configuration

### ArcGIS Settings

Before running the application, update the `appsettings.json` file with your ArcGIS configuration:

```json
{
  "ArcGIS": {
    "PortalUrl": "https://www.arcgis.com",
    "AdminCredentials": {
      "Username": "your_admin_username",
      "Password": "your_admin_password"
    },
    "DefaultUserSettings": {
      "Role": "org_user",
      "UserType": "creator"
    }
  }
}
```

**Important:** The admin credentials are required for creating new users through the sign-up endpoint. Make sure the admin account has sufficient privileges to create users in your ArcGIS organization.

## How to Test

### 1. Start the Application

```bash
dotnet run
```

The application will start on `https://localhost:7xxx` or `http://localhost:5xxx`.

### 2. Access Swagger UI

Navigate to `https://localhost:7xxx/swagger` to access the Swagger UI.

### 3. Testing User Registration

#### Sign Up New Users

1. **Create a New User:**
   - Use the `POST /api/Auth/signup` endpoint
   - Provide user details:
     ```json
     {
       "username": "newuser123",
       "password": "SecurePassword123!",
       "firstName": "John",
       "lastName": "Doe",
       "email": "john.doe@example.com"
     }
     ```
   - The endpoint validates input and creates the user in ArcGIS
   - Returns success/failure response with details

2. **Username Requirements:**
   - 6-24 characters long
   - Alphanumeric characters and underscores only
   - Must be unique in the ArcGIS organization

3. **Password Requirements:**
   - 8-128 characters long
   - Should follow strong password guidelines

### 4. Testing Authentication

#### Option 1: Using Swagger UI

1. **Get a Token:**
   - Use the `POST /api/Auth/login` endpoint
   - Provide your ArcGIS Online credentials:
     ```json
     {
       "username": "your_arcgis_username",
       "password": "your_arcgis_password"
     }
     ```
   - Copy the returned token

2. **Authorize in Swagger:**
   - Click the "Authorize" button in Swagger UI
   - Enter: `Bearer YOUR_TOKEN_HERE`
   - Click "Authorize"

3. **Test Secured Endpoints:**
   - Try accessing `/api/Auth/profile`
   - Try accessing `/api/MapData/layers`
   - Try accessing `/api/MapData/services`
   - Try accessing `/WeatherForecast`

#### Option 2: Using curl/Postman

1. **Sign Up a New User:**
   ```bash
   curl -X POST "https://localhost:7xxx/api/Auth/signup" \
        -H "Content-Type: application/json" \
        -d '{
          "username": "testuser123",
          "password": "SecurePassword123!",
          "firstName": "John",
          "lastName": "Doe",
          "email": "john.doe@example.com"
        }'
   ```

2. **Get a Token:**
   ```bash
   curl -X POST "https://localhost:7xxx/api/Auth/login" \
        -H "Content-Type: application/json" \
        -d '{"username":"testuser123","password":"SecurePassword123!"}'
   ```

3. **Use Token to Access Secured Endpoints:**
   ```bash
   curl -X GET "https://localhost:7xxx/api/Auth/profile" \
        -H "Authorization: Bearer YOUR_TOKEN_HERE"
   
   curl -X GET "https://localhost:7xxx/api/MapData/layers" \
        -H "Authorization: Bearer YOUR_TOKEN_HERE"
        
   curl -X GET "https://localhost:7xxx/WeatherForecast" \
        -H "Authorization: Bearer YOUR_TOKEN_HERE"
   ```

**Note:** The token can be sent with or without the "Bearer " prefix. Both formats work:
- `Authorization: Bearer YOUR_TOKEN_HERE`
- `Authorization: YOUR_TOKEN_HERE`

### 5. Available Endpoints

#### Public Endpoints:
- `POST /api/Auth/signup` - **Create new ArcGIS user account**
- `POST /api/Auth/login` - Get ArcGIS token with username/password

#### Secured Endpoints (require ArcGIS token):
- `GET /api/Auth/profile` - Get user profile information
- `GET /api/MapData/layers` - Get available map layers
- `GET /api/MapData/services` - Get available map services
- `GET /WeatherForecast` - Get weather forecast data

## User Registration Flow

1. **Public Sign-Up:** User provides registration details to `/api/Auth/signup`
2. **Input Validation:** API validates username format, password strength, and email format
3. **Admin Authentication:** API authenticates with ArcGIS using admin credentials
4. **User Creation:** API calls ArcGIS Portal Admin API to create the user
5. **Response:** API returns success/failure with appropriate details
6. **User Login:** Newly created user can immediately log in using `/api/Auth/login`

## Authentication Flow

1. **User Login:** Provide ArcGIS Online username and password to `/api/Auth/login`
2. **Token Generation:** The API calls ArcGIS Online to generate a token
3. **Token Usage:** Include the token in the `Authorization` header as `Bearer {token}` or just `{token}`
4. **Token Validation:** For each secured request, the authentication handler validates the token with ArcGIS Online
5. **Access Granted:** If the token is valid, the request proceeds and user claims are attached

## Architecture

- **ArcGisAuthenticationHandler:** Custom authentication handler that validates tokens with ArcGIS Online and sets up claims
- **ArcGisRequirement:** Authorization requirement for ArcGIS authentication
- **ArcGisTokenHandler:** Additional authorization handler for complex authorization scenarios
- **ArcGisTokenService:** Service for generating tokens and creating users (enhanced with admin operations)
- **AuthController:** Provides login, sign-up endpoints and user profile
- **MapDataController:** Example secured controller for GIS data
- **WeatherForecastController:** Modified to require ArcGIS authentication

## Security Considerations

- **Admin Credentials:** Stored securely in configuration and used only for user creation
- **Token Validation:** Tokens are validated in real-time with ArcGIS Online
- **Input Validation:** User registration data is thoroughly validated
- **Error Handling:** Sensitive admin authentication errors are not exposed to clients
- **HTTPS Enforcement:** Required in production environments
- **User Permissions:** New users are created with configurable default roles and permissions
- **Logging:** Comprehensive logging for authentication and registration events

## Development Notes

- The application uses .NET 8
- ArcGIS tokens are short-lived and need to be refreshed periodically
- Token validation happens on every request to ensure security
- User creation requires admin privileges in ArcGIS organization
- The authentication handler supports both "Bearer token" and "token" formats
- Configuration allows customization of default user roles and types