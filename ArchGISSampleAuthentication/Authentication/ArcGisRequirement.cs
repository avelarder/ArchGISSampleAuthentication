using Microsoft.AspNetCore.Authorization;

namespace ArchGISSampleAuthentication.Authentication
{
    public class ArcGisRequirement : IAuthorizationRequirement
    {
        // This requirement represents the need for a valid ArcGIS token
    }
}