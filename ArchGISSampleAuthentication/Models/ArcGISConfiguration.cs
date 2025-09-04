namespace ArchGISSampleAuthentication.Models
{
    public class ArcGISConfiguration
    {
        public const string SectionName = "ArcGIS";
        
        public string PortalUrl { get; set; } = string.Empty;
        public OAuthSettings OAuth { get; set; } = new();
        public DefaultUserSettings DefaultUserSettings { get; set; } = new();
    }

    public class OAuthSettings
    {
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string RedirectUri { get; set; } = string.Empty;
    }

    public class DefaultUserSettings
    {
        public string Role { get; set; } = "org_user";
        public string UserType { get; set; } = "creator";
    }
}