using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArchGISSampleAuthentication.Services;
using ArchGISSampleAuthentication.Models;

namespace ArchGISSampleAuthentication.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IArcGisTokenService _tokenService;
        private readonly IArcGisOAuthService _oauthService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            IArcGisTokenService tokenService, 
            IArcGisOAuthService oauthService,
            ILogger<AuthController> logger)
        {
            _tokenService = tokenService;
            _oauthService = oauthService;
            _logger = logger;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
            {
                return BadRequest("Username and password are required");
            }

            var token = await _tokenService.GetTokenAsync(request.Username, request.Password);
            
            if (token != null)
            {
                return Ok(new { token });
            }

            return Unauthorized("Invalid credentials");
        }

        [HttpPost("signup")]
        [AllowAnonymous]
        public async Task<IActionResult> SignUp([FromBody] UserSignUpRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                _logger.LogInformation("Attempting to create ArcGIS user via OAuth: {Username}", request.Username);
                
                // Validate OAuth configuration first
                var isConfigValid = await _oauthService.ValidateOAuthConfigurationAsync();
                if (!isConfigValid)
                {
                    _logger.LogError("OAuth configuration validation failed");
                    return StatusCode(500, new UserSignUpResponse
                    {
                        Success = false,
                        Message = "Service configuration error. Please contact the administrator."
                    });
                }

                var result = await _oauthService.CreateUserViaOAuthAsync(request);

                if (result.Success)
                {
                    var response = new UserSignUpResponse
                    {
                        Success = true,
                        Message = "User created successfully via OAuth",
                        Username = result.Username,
                        AdditionalInfo = new Dictionary<string, object>
                        {
                            { "authentication_method", "oauth" },
                            { "next_steps", "You can now log in using your credentials" },
                            { "created_at", DateTime.UtcNow }
                        }
                    };

                    _logger.LogInformation("Successfully created ArcGIS user via OAuth: {Username}", request.Username);
                    return Ok(response);
                }
                else
                {
                    var errorResponse = new UserSignUpResponse
                    {
                        Success = false,
                        Message = result.Error?.Message ?? "User creation failed",
                        AdditionalInfo = new Dictionary<string, object>
                        {
                            { "error_code", result.Error?.Code ?? 0 },
                            { "error_details", result.Error?.Details ?? Array.Empty<string>() },
                            { "authentication_method", "oauth" }
                        }
                    };

                    _logger.LogWarning("Failed to create ArcGIS user via OAuth {Username}: {Error}", 
                        request.Username, result.Error?.Message);

                    // Return appropriate HTTP status based on error code
                    return result.Error?.Code switch
                    {
                        400 or 409 => BadRequest(errorResponse), // Bad request or conflict (user exists)
                        401 or 403 => StatusCode(500, new UserSignUpResponse // OAuth auth issues - don't expose to client
                        {
                            Success = false,
                            Message = "Service authentication error. Please contact the administrator."
                        }),
                        _ => StatusCode(500, errorResponse)
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during OAuth user signup for: {Username}", request.Username);
                
                var errorResponse = new UserSignUpResponse
                {
                    Success = false,
                    Message = "An unexpected error occurred during registration"
                };

                return StatusCode(500, errorResponse);
            }
        }

        [HttpGet("oauth/status")]
        [AllowAnonymous]
        public async Task<IActionResult> GetOAuthStatus()
        {
            try
            {
                var isValid = await _oauthService.ValidateOAuthConfigurationAsync();
                return Ok(new 
                { 
                    oauthConfigured = isValid,
                    message = isValid ? "OAuth is properly configured" : "OAuth configuration is invalid or incomplete"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking OAuth status");
                return Ok(new 
                { 
                    oauthConfigured = false,
                    message = "Error validating OAuth configuration"
                });
            }
        }

        [HttpGet("profile")]
        [Authorize]
        public IActionResult GetProfile()
        {
            var username = User.FindFirst("username")?.Value;
            var fullName = User.FindFirst("fullname")?.Value;
            
            return Ok(new 
            { 
                username, 
                fullName,
                message = "Successfully authenticated with ArcGIS token!"
            });
        }
    }

    public class LoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}