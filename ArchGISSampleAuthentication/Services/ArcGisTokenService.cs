using System.Text;
using System.Text.Json;
using ArchGISSampleAuthentication.Models;
using Microsoft.Extensions.Options;

namespace ArchGISSampleAuthentication.Services
{
    public interface IArcGisTokenService
    {
        Task<string?> GetTokenAsync(string username, string password);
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
    }
}