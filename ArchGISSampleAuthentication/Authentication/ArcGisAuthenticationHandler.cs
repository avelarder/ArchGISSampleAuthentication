using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace ArchGISSampleAuthentication.Authentication
{
    public class ArcGisAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly HttpClient _httpClient;

        public ArcGisAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            HttpClient httpClient)
            : base(options, logger, encoder)
        {
            _httpClient = httpClient;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            // Check if Authorization header exists
            if (!Request.Headers.ContainsKey("Authorization"))
            {
                return AuthenticateResult.NoResult();
            }

            var authHeader = Request.Headers["Authorization"].ToString();
            if (string.IsNullOrEmpty(authHeader))
            {
                return AuthenticateResult.NoResult();
            }

            string token;
            if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                token = authHeader["Bearer ".Length..].Trim();
            }
            else
            {
                // Handle case where token is sent without "Bearer " prefix
                token = authHeader.Trim();
            }

            if (string.IsNullOrEmpty(token))
            {
                return AuthenticateResult.Fail("Invalid token format");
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
                        Logger.LogInformation("Successfully validated ArcGIS token for user: {Username}", username.GetString());

                        // Create claims
                        var claims = new List<Claim>
                        {
                            new(ClaimTypes.Name, username.GetString() ?? ""),
                            new("username", username.GetString() ?? ""),
                            new("token_type", "arcgis")
                        };

                        if (userInfo.TryGetProperty("fullName", out var fullName))
                        {
                            claims.Add(new("fullname", fullName.GetString() ?? ""));
                        }

                        var identity = new ClaimsIdentity(claims, Scheme.Name);
                        var principal = new ClaimsPrincipal(identity);
                        var ticket = new AuthenticationTicket(principal, Scheme.Name);

                        return AuthenticateResult.Success(ticket);
                    }
                    else if (userInfo.TryGetProperty("error", out var error))
                    {
                        Logger.LogWarning("ArcGIS token validation failed: {Error}", error.ToString());
                        return AuthenticateResult.Fail($"Token validation failed: {error}");
                    }
                }

                Logger.LogWarning("ArcGIS token validation failed with status: {StatusCode}", response.StatusCode);
                return AuthenticateResult.Fail("Token validation failed");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error validating ArcGIS token");
                return AuthenticateResult.Fail("Token validation error");
            }
        }
    }
}