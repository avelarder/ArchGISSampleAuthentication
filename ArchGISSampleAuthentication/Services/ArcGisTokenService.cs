using System.Text;
using System.Text.Json;
using ArchGISSampleAuthentication.Models;
using Microsoft.Extensions.Options;

namespace ArchGISSampleAuthentication.Services
{
    public interface IArcGisTokenService
    {
        Task<string?> GetTokenAsync(string username, string password);
        Task<string?> GetAdminTokenAsync();
        Task<ArcGISCreateUserResponse> CreateUserAsync(UserSignUpRequest request);
    }

    public class ArcGisTokenService : IArcGisTokenService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ArcGisTokenService> _logger;
        private readonly ArcGISConfiguration _config;

        public ArcGisTokenService(
            HttpClient httpClient, 
            ILogger<ArcGisTokenService> logger,
            IOptions<ArcGISConfiguration> config)
        {
            _httpClient = httpClient;
            _logger = logger;
            _config = config.Value;
        }

        public async Task<string?> GetTokenAsync(string username, string password)
        {
            try
            {
                var tokenUrl = $"{_config.PortalUrl}/sharing/rest/generateToken";
                
                var parameters = new Dictionary<string, string>
                {
                    {"username", username},
                    {"password", password},
                    {"referer", _config.PortalUrl},
                    {"f", "json"}
                };

                var encodedContent = new FormUrlEncodedContent(parameters);
                var response = await _httpClient.PostAsync(tokenUrl, encodedContent);

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var tokenResponse = JsonSerializer.Deserialize<JsonElement>(content);

                    if (tokenResponse.TryGetProperty("token", out var token))
                    {
                        _logger.LogInformation("Successfully generated ArcGIS token for user: {Username}", username);
                        return token.GetString();
                    }
                    else if (tokenResponse.TryGetProperty("error", out var error))
                    {
                        _logger.LogWarning("ArcGIS token generation failed: {Error}", error.ToString());
                    }
                }
                else
                {
                    _logger.LogWarning("ArcGIS token generation failed with status: {StatusCode}", response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating ArcGIS token for user: {Username}", username);
            }

            return null;
        }

        public async Task<string?> GetAdminTokenAsync()
        {
            try
            {
                var tokenUrl = $"{_config.PortalUrl}/sharing/rest/generateToken";
                
                var parameters = new Dictionary<string, string>
                {
                    {"username", _config.AdminCredentials.Username},
                    {"password", _config.AdminCredentials.Password},
                    {"client", "requestip"},
                    {"expiration", "60"},
                    {"f", "json"}
                };

                var encodedContent = new FormUrlEncodedContent(parameters);
                var response = await _httpClient.PostAsync(tokenUrl, encodedContent);

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var tokenResponse = JsonSerializer.Deserialize<JsonElement>(content);

                    if (tokenResponse.TryGetProperty("token", out var token))
                    {
                        _logger.LogInformation("Successfully generated ArcGIS admin token");
                        return token.GetString();
                    }
                    else if (tokenResponse.TryGetProperty("error", out var error))
                    {
                        _logger.LogWarning("ArcGIS admin token generation failed: {Error}", error.ToString());
                    }
                }
                else
                {
                    _logger.LogWarning("ArcGIS admin token generation failed with status: {StatusCode}", response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating ArcGIS admin token");
            }

            return null;
        }

        public async Task<ArcGISCreateUserResponse> CreateUserAsync(UserSignUpRequest request)
        {
            try
            {
                var adminToken = await GetAdminTokenAsync();
                if (string.IsNullOrEmpty(adminToken))
                {
                    return new ArcGISCreateUserResponse
                    {
                        Success = false,
                        Error = new ArcGISError
                        {
                            Code = 500,
                            Message = "Failed to obtain admin token",
                            Details = new[] { "Unable to authenticate with ArcGIS admin credentials" }
                        }
                    };
                }

                var createUserUrl = $"{_config.PortalUrl}/arcgis/portaladmin/security/users/createUser";
                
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
                    { "token", adminToken }
                };

                var response = await _httpClient.PostAsync(createUserUrl, new FormUrlEncodedContent(formData));
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var createUserResponse = JsonSerializer.Deserialize<JsonElement>(content);

                    if (createUserResponse.TryGetProperty("success", out var success) && success.GetBoolean())
                    {
                        _logger.LogInformation("Successfully created ArcGIS user: {Username}", request.Username);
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

                        _logger.LogWarning("ArcGIS user creation failed: {Error}", error.ToString());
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

                _logger.LogWarning("ArcGIS user creation failed with status: {StatusCode}, Content: {Content}", response.StatusCode, content);
                return new ArcGISCreateUserResponse
                {
                    Success = false,
                    Error = new ArcGISError
                    {
                        Code = (int)response.StatusCode,
                        Message = "User creation failed",
                        Details = new[] { content }
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating ArcGIS user: {Username}", request.Username);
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