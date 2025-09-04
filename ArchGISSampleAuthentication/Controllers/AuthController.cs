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
        private readonly ILogger<AuthController> _logger;

        public AuthController(IArcGisTokenService tokenService, ILogger<AuthController> logger)
        {
            _tokenService = tokenService;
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
                _logger.LogInformation("Attempting to create ArcGIS user: {Username}", request.Username);
                
                var result = await _tokenService.CreateUserAsync(request);

                if (result.Success)
                {
                    var response = new UserSignUpResponse
                    {
                        Success = true,
                        Message = "User created successfully",
                        Username = result.Username,
                        AdditionalInfo = new Dictionary<string, object>
                        {
                            { "next_steps", "You can now log in using your credentials" },
                            { "created_at", DateTime.UtcNow }
                        }
                    };

                    _logger.LogInformation("Successfully created ArcGIS user: {Username}", request.Username);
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
                            { "error_details", result.Error?.Details ?? Array.Empty<string>() }
                        }
                    };

                    _logger.LogWarning("Failed to create ArcGIS user {Username}: {Error}", 
                        request.Username, result.Error?.Message);

                    // Return appropriate HTTP status based on error code
                    return result.Error?.Code switch
                    {
                        400 or 409 => BadRequest(errorResponse), // Bad request or conflict (user exists)
                        401 or 403 => StatusCode(500, errorResponse), // Admin auth issues - don't expose to client
                        _ => StatusCode(500, errorResponse)
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during user signup for: {Username}", request.Username);
                
                var errorResponse = new UserSignUpResponse
                {
                    Success = false,
                    Message = "An unexpected error occurred during registration"
                };

                return StatusCode(500, errorResponse);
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