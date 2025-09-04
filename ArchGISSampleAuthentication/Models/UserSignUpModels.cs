using System.ComponentModel.DataAnnotations;

namespace ArchGISSampleAuthentication.Models
{
    public class UserSignUpRequest
    {
        [Required]
        [StringLength(24, MinimumLength = 6, ErrorMessage = "Username must be between 6 and 24 characters")]
        [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username can only contain alphanumeric characters and underscores")]
        public string Username { get; set; } = string.Empty;

        [Required]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Password must be between 8 and 128 characters")]
        public string Password { get; set; } = string.Empty;

        [Required]
        [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; } = string.Empty;

        public string? Role { get; set; }
        public string? UserType { get; set; }
    }

    public class UserSignUpResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? Username { get; set; }
        public Dictionary<string, object>? AdditionalInfo { get; set; }
    }

    public class ArcGISCreateUserResponse
    {
        public bool Success { get; set; }
        public string? Username { get; set; }
        public ArcGISError? Error { get; set; }
    }

    public class ArcGISError
    {
        public int Code { get; set; }
        public string Message { get; set; } = string.Empty;
        public string[] Details { get; set; } = Array.Empty<string>();
    }
}