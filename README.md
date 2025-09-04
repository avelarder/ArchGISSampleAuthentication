# ArcGIS Sample Authentication

This project demonstrates how to implement ArcGIS authentication in a .NET Core 8 Web API.

## Features

- ArcGIS token-based authentication
- Custom authentication handler for validating ArcGIS tokens
- Login endpoint for obtaining tokens with username/password
- Secured API endpoints that require valid ArcGIS tokens
- Swagger UI with Bearer token support

## How to Test

### 1. Start the Application

```bash
dotnet run
```

The application will start on `https://localhost:7xxx` or `http://localhost:5xxx`.

### 2. Access Swagger UI

Navigate to `https://localhost:7xxx/swagger` to access the Swagger UI.

### 3. Testing Authentication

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

1. **Get a Token:**
   ```bash
   curl -X POST "https://localhost:7xxx/api/Auth/login" \
        -H "Content-Type: application/json" \
        -d '{"username":"your_username","password":"your_password"}'
   ```

2. **Use Token to Access Secured Endpoints:**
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

### 4. Available Endpoints

#### Public Endpoints:
- `POST /api/Auth/login` - Get ArcGIS token with username/password

#### Secured Endpoints (require ArcGIS token):
- `GET /api/Auth/profile` - Get user profile information
- `GET /api/MapData/layers` - Get available map layers
- `GET /api/MapData/services` - Get available map services
- `GET /WeatherForecast` - Get weather forecast data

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
- **ArcGisTokenService:** Service for generating tokens from username/password
- **AuthController:** Provides login endpoint and user profile
- **MapDataController:** Example secured controller for GIS data
- **WeatherForecastController:** Modified to require ArcGIS authentication

## Security Considerations

- Tokens are validated in real-time with ArcGIS Online
- User information is extracted and added as claims
- All secured endpoints require valid ArcGIS tokens
- HTTPS is enforced in production environments
- Default authentication scheme is configured to handle all secured endpoints

## Development Notes

- The application uses .NET 8
- ArcGIS tokens are short-lived and need to be refreshed periodically
- Token validation happens on every request to ensure security
- Logging is implemented for authentication events
- The authentication handler supports both "Bearer token" and "token" formats