using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArchGISSampleAuthentication.Services;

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

        [HttpGet("profile")]
        [Authorize(Policy = "ArcGisPolicy")]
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