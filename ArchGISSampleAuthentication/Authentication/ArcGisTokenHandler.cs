using Microsoft.AspNetCore.Authorization;
using System.Text.Json;

namespace ArchGISSampleAuthentication.Authentication
{
    public class ArcGisTokenHandler : AuthorizationHandler<ArcGisRequirement>
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ArcGisTokenHandler> _logger;

        public ArcGisTokenHandler(HttpClient httpClient, ILogger<ArcGisTokenHandler> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context, 
            ArcGisRequirement requirement)
        {
            var httpContext = context.Resource as HttpContext;
            if (httpContext == null)
            {
                _logger.LogWarning("HttpContext is null");
                return;
            }

            // Extract token from Authorization header
            var authHeader = httpContext.Request.Headers["Authorization"].ToString();
            if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
            {
                _logger.LogWarning("No valid Authorization header found");
                return;
            }

            var token = authHeader.Replace("Bearer ", "");
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("No token found in Authorization header");
                return;
            }

            try
            {
                // Validate token with ArcGIS API
                var validationUrl = $"https://www.arcgis.com/sharing/rest/community/self?f=json&token={token}";
                var response = await _httpClient.GetAsync(validationUrl);

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var userInfo = JsonSerializer.Deserialize<JsonElement>(content);

                    // Check if the response contains user information (valid token)
                    if (userInfo.TryGetProperty("username", out var username))
                    {
                        _logger.LogInformation("Successfully validated ArcGIS token for user: {Username}", username.GetString());
                        
                        // Add user claims
                        var claims = new List<System.Security.Claims.Claim>
                        {
                            new("username", username.GetString() ?? ""),
                            new("token_type", "arcgis")
                        };

                        if (userInfo.TryGetProperty("fullName", out var fullName))
                        {
                            claims.Add(new("fullname", fullName.GetString() ?? ""));
                        }

                        var identity = new System.Security.Claims.ClaimsIdentity(claims, "ArcGIS");
                        httpContext.User = new System.Security.Claims.ClaimsPrincipal(identity);

                        context.Succeed(requirement);
                        return;
                    }
                }

                _logger.LogWarning("ArcGIS token validation failed with status: {StatusCode}", response.StatusCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating ArcGIS token");
            }

            // If we reach here, validation failed
            context.Fail();
        }
    }
}