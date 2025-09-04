# ArcGIS Sample Authentication

This project demonstrates how to implement ArcGIS authentication in a .NET Core 8 Web API with OAuth 2.0 user registration capabilities.

## Features

- ArcGIS token-based authentication
- **OAuth 2.0 user registration for secure user creation**
- Custom authentication handler for validating ArcGIS tokens
- Login endpoint for obtaining tokens with username/password
- Secured API endpoints that require valid ArcGIS tokens
- Swagger UI with Bearer token support

## Configuration

### ArcGIS OAuth 2.0 Setup

Before running the application, you need to:

1. **Register your application with ArcGIS:**
   - Go to [ArcGIS Developers](https://developers.arcgis.com/)
   - Create a new application
   - Note down the `Client ID` and `Client Secret`
   - Set appropriate redirect URIs

2. **Update `appsettings.json`:**

```json
{
  "ArcGIS": {
    "PortalUrl": "https://www.arcgis.com",
    "OAuth": {
      "ClientId": "your_application_client_id",
      "ClientSecret": "your_application_client_secret",
      "RedirectUri": "https://your-app.com/callback"
    },
    "DefaultUserSettings": {
      "Role": "org_user",
      "UserType": "creator"
    }
  }
}
```

**Security Note:** The OAuth approach eliminates the need for admin credentials in your application configuration, making it much more secure than previous approaches.

## OAuth 2.0 Flow

### User Registration Flow
1. **Application Authentication**: Your app authenticates with ArcGIS using OAuth Client Credentials flow
2. **Token Acquisition**: Receives an application-level access token
3. **User Creation**: Uses the application token to create users via ArcGIS REST API
4. **Secure Storage**: No admin credentials stored in application configuration

### OAuth Token Management
- Tokens are cached and automatically refreshed
- Built-in token expiry handling
- Secure client credentials flow implementation

## How to Test

### 1. Start the Application

```bash
dotnet run
```

The application will start on `https://localhost:7xxx` or `http://localhost:5xxx`.

### 2. Verify OAuth Configuration

Navigate to `https://localhost:7xxx/api/auth/oauth/status` to verify your OAuth configuration is working correctly.

### 3. Access Swagger UI

Navigate to `https://localhost:7xxx/swagger` to access the Swagger UI.

### 4. Testing User Registration

#### OAuth-Based Sign Up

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
   - The endpoint uses OAuth to securely create the user in ArcGIS
   - Returns success/failure response with details

2. **Username Requirements:**
   - 6-24 characters long
   - Alphanumeric characters and underscores only
   - Must be unique in the ArcGIS organization

3. **Password Requirements:**
   - 8-128 characters long
   - Should follow strong password guidelines

### 5. Testing Authentication

#### Using curl/Postman

1. **Check OAuth Status:**
   ```bash
   curl -X GET "https://localhost:7xxx/api/auth/oauth/status"
   ```

2. **Sign Up a New User:**
   ```bash
   curl -X POST "https://localhost:7xxx/api/auth/signup" \
        -H "Content-Type: application/json" \
        -d '{
          "username": "testuser123",
          "password": "SecurePassword123!",
          "firstName": "John",
          "lastName": "Doe",
          "email": "john.doe@example.com"
        }'
   ```

3. **Get a Token:**
   ```bash
   curl -X POST "https://localhost:7xxx/api/auth/login" \
        -H "Content-Type: application/json" \
        -d '{"username":"testuser123","password":"SecurePassword123!"}'
   ```

4. **Use Token to Access Secured Endpoints:**
   ```bash
   curl -X GET "https://localhost:7xxx/api/auth/profile" \
        -H "Authorization: Bearer YOUR_TOKEN_HERE"
   ```

### 6. Available Endpoints

#### Public Endpoints:
- `GET /api/auth/oauth/status` - **Check OAuth configuration status**
- `POST /api/auth/signup` - **Create new ArcGIS user account via OAuth**
- `POST /api/auth/login` - Get ArcGIS token with username/password

#### Secured Endpoints (require ArcGIS token):
- `GET /api/auth/profile` - Get user profile information
- `GET /api/mapdata/layers` - Get available map layers
- `GET /api/mapdata/services` - Get available map services
- `GET /WeatherForecast` - Get weather forecast data

## OAuth 2.0 User Registration Flow

1. **OAuth Configuration Check**: API validates OAuth client credentials
2. **Application Token**: API obtains application-level access token using client credentials flow
3. **Input Validation**: API validates username format, password strength, and email format
4. **User Creation**: API calls ArcGIS REST API to create the user using application token
5. **Response**: API returns success/failure with appropriate details
6. **User Login**: Newly created user can immediately log in using `/api/auth/login`

## Authentication Flow

1. **User Login:** Provide ArcGIS Online username and password to `/api/auth/login`
2. **Token Generation:** The API calls ArcGIS Online to generate a user token
3. **Token Usage:** Include the token in the `Authorization` header as `Bearer {token}` or just `{token}`
4. **Token Validation:** For each secured request, the authentication handler validates the token with ArcGIS Online
5. **Access Granted:** If the token is valid, the request proceeds and user claims are attached

## Architecture

- **ArcGisOAuthService:** Handles OAuth 2.0 client credentials flow and user creation
- **ArcGisAuthenticationHandler:** Custom authentication handler that validates tokens with ArcGIS Online and sets up claims
- **ArcGisRequirement:** Authorization requirement for ArcGIS authentication
- **ArcGisTokenHandler:** Additional authorization handler for complex authorization scenarios
- **ArcGisTokenService:** Service for generating user tokens (simplified from previous version)
- **AuthController:** Provides login, OAuth-based sign-up endpoints and user profile
- **MapDataController:** Example secured controller for GIS data
- **WeatherForecastController:** Modified to require ArcGIS authentication

## Security Considerations

- **No Admin Credentials:** OAuth eliminates the need to store admin credentials in application configuration
- **Client Credentials Flow:** Secure OAuth 2.0 implementation for application-level authentication
- **Token Caching:** Application tokens are cached and automatically refreshed for performance
- **Token Validation:** User tokens are validated in real-time with ArcGIS Online
- **Input Validation:** User registration data is thoroughly validated
- **Error Handling:** OAuth authentication errors are properly handled and not exposed to clients
- **HTTPS Enforcement:** Required in production environments
- **User Permissions:** New users are created with configurable default roles and permissions
- **Logging:** Comprehensive logging for authentication and registration events

## OAuth 2.0 Setup Guide

### Step 1: Create ArcGIS Application
1. Visit [ArcGIS Developers](https://developers.arcgis.com/)
2. Sign in with your ArcGIS account
3. Go to "Applications" and click "Create Application"
4. Fill in application details
5. Note the `Client ID` and `Client Secret`

### Step 2: Configure Application Permissions
1. In your application settings, ensure you have permissions for:
   - User management
   - Organization administration (if creating users for an organization)

### Step 3: Update Configuration
1. Replace `your_application_client_id` and `your_application_client_secret` in `appsettings.json`
2. Set appropriate redirect URI if needed

## Development Notes

- The application uses .NET 8
- OAuth 2.0 client credentials flow for secure application authentication
- Application tokens are cached for performance and automatically refreshed
- User tokens are short-lived and need to be refreshed periodically
- Token validation happens on every request to ensure security
- The authentication handler supports both "Bearer token" and "token" formats
- Configuration allows customization of default user roles and types
- OAuth configuration is validated on startup and available via status endpoint