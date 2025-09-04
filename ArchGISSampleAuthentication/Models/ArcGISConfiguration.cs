namespace ArchGISSampleAuthentication.Models
{
    public class ArcGISConfiguration
    {
        public const string SectionName = "ArcGIS";
        
        public string PortalUrl { get; set; } = string.Empty;
        public AdminCredentials AdminCredentials { get; set; } = new();
        public DefaultUserSettings DefaultUserSettings { get; set; } = new();
    }

    public class AdminCredentials
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class DefaultUserSettings
    {
        public string Role { get; set; } = "org_user";
        public string UserType { get; set; } = "creator";
    }
}