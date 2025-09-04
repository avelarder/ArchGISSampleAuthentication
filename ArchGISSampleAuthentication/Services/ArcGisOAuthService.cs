using Microsoft.Extensions.Options;
using System.Text.Json;
using ArchGISSampleAuthentication.Models;

namespace ArchGISSampleAuthentication.Services
{
    public interface IArcGisOAuthService
    {
        Task<string?> GetApplicationTokenAsync();
        Task<ArcGISCreateUserResponse> CreateUserViaOAuthAsync(UserSignUpRequest request);
        Task<bool> ValidateOAuthConfigurationAsync();
    }

    public class ArcGisOAuthService : IArcGisOAuthService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ArcGisOAuthService> _logger;
        private readonly ArcGISConfiguration _config;
        private string? _cachedToken;
        private DateTime _tokenExpiry = DateTime.MinValue;

        public ArcGisOAuthService(
            HttpClient httpClient,
            ILogger<ArcGisOAuthService> logger,
            IOptions<ArcGISConfiguration> config)
        {
            _httpClient = httpClient;
            _logger = logger;
            _config = config.Value;
        }

        public async Task<bool> ValidateOAuthConfigurationAsync()
        {
            if (string.IsNullOrEmpty(_config.OAuth.ClientId) || 
                string.IsNullOrEmpty(_config.OAuth.ClientSecret))
            {
                _logger.LogError("OAuth configuration is incomplete. ClientId and ClientSecret are required.");
                return false;
            }

            try
            {
                var token = await GetApplicationTokenAsync();
                return !string.IsNullOrEmpty(token);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OAuth configuration validation failed");
                return false;
            }
        }

        public async Task<string?> GetApplicationTokenAsync()
        {
            // Return cached token if still valid
            if (!string.IsNullOrEmpty(_cachedToken) && DateTime.UtcNow < _tokenExpiry)
            {
                return _cachedToken;
            }

            try
            {
                var tokenUrl = $"{_config.PortalUrl}/sharing/rest/oauth2/token";
                
                var parameters = new Dictionary<string, string>
                {
                    { "grant_type", "client_credentials" },
                    { "client_id", _config.OAuth.ClientId },
                    { "client_secret", _config.OAuth.ClientSecret },
                    { "f", "json" }
                };

                var response = await _httpClient.PostAsync(tokenUrl, new FormUrlEncodedContent(parameters));
                
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var tokenResponse = JsonSerializer.Deserialize<JsonElement>(content);

                    if (tokenResponse.TryGetProperty("access_token", out var token))
                    {
                        _cachedToken = token.GetString();
                        
                        // Set expiry time (default to 1 hour if not provided)
                        var expiresIn = tokenResponse.TryGetProperty("expires_in", out var expiry) 
                            ? expiry.GetInt32() 
                            : 3600;
                        
                        _tokenExpiry = DateTime.UtcNow.AddSeconds(expiresIn - 60); // 1 minute buffer
                        
                        _logger.LogInformation("Successfully obtained OAuth application token");
                        return _cachedToken;
                    }
                    else if (tokenResponse.TryGetProperty("error", out var error))
                    {
                        _logger.LogWarning("OAuth token request failed: {Error}", error.ToString());
                    }
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("Failed to obtain OAuth token. Status: {StatusCode}, Content: {Content}", 
                        response.StatusCode, errorContent);
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error obtaining OAuth application token");
                return null;
            }
        }

        public async Task<ArcGISCreateUserResponse> CreateUserViaOAuthAsync(UserSignUpRequest request)
        {
            try
            {
                var appToken = await GetApplicationTokenAsync();
                if (string.IsNullOrEmpty(appToken))
                {
                    return new ArcGISCreateUserResponse
                    {
                        Success = false,
                        Error = new ArcGISError
                        {
                            Code = 401,
                            Message = "Failed to obtain application token",
                            Details = new[] { "Unable to authenticate with OAuth credentials. Please check your OAuth configuration." }
                        }
                    };
                }

                // Use OAuth token to create user via Portal Admin API
                var createUserUrl = $"{_config.PortalUrl}/sharing/rest/community/createUser";
                
                var formData = new Dictionary<string, string>
                {
                    { "username", request.Username },
                    { "password", request.Password },
                    { "firstname", request.FirstName },
                    { "lastname", request.LastName },
                    { "email", request.Email },
                    { "role", request.Role ?? _config.DefaultUserSettings.Role },
                    { "userType", request.UserType ?? _config.DefaultUserSettings.UserType },
                    { "f", "json" },
                    { "token", appToken }
                };

                var response = await _httpClient.PostAsync(createUserUrl, new FormUrlEncodedContent(formData));
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var createUserResponse = JsonSerializer.Deserialize<JsonElement>(content);

                    if (createUserResponse.TryGetProperty("success", out var success) && success.GetBoolean())
                    {
                        _logger.LogInformation("Successfully created ArcGIS user via OAuth: {Username}", request.Username);
                        return new ArcGISCreateUserResponse
                        {
                            Success = true,
                            Username = request.Username
                        };
                    }
                    else if (createUserResponse.TryGetProperty("error", out var error))
                    {
                        var errorCode = error.TryGetProperty("code", out var code) ? code.GetInt32() : 0;
                        var errorMessage = error.TryGetProperty("message", out var message) ? message.GetString() ?? "Unknown error" : "Unknown error";
                        var errorDetails = error.TryGetProperty("details", out var details) 
                            ? details.EnumerateArray().Select(d => d.GetString() ?? "").ToArray()
                            : Array.Empty<string>();

                        _logger.LogWarning("ArcGIS user creation via OAuth failed: {Error}", error.ToString());
                        return new ArcGISCreateUserResponse
                        {
                            Success = false,
                            Error = new ArcGISError
                            {
                                Code = errorCode,
                                Message = errorMessage,
                                Details = errorDetails
                            }
                        };
                    }
                }

                _logger.LogWarning("ArcGIS user creation via OAuth failed with status: {StatusCode}, Content: {Content}", 
                    response.StatusCode, content);
                
                return new ArcGISCreateUserResponse
                {
                    Success = false,
                    Error = new ArcGISError
                    {
                        Code = (int)response.StatusCode,
                        Message = "User creation failed",
                        Details = new[] { $"HTTP {response.StatusCode}: {content}" }
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating ArcGIS user via OAuth: {Username}", request.Username);
                return new ArcGISCreateUserResponse
                {
                    Success = false,
                    Error = new ArcGISError
                    {
                        Code = 500,
                        Message = "Internal server error",
                        Details = new[] { ex.Message }
                    }
                };
            }
        }
    }
}