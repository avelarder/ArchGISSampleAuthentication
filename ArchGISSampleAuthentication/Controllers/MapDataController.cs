using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchGISSampleAuthentication.Controllers
{
    [Authorize(Policy = "ArcGisPolicy")]
    [ApiController]
    [Route("api/[controller]")]
    public class MapDataController : ControllerBase
    {
        private readonly ILogger<MapDataController> _logger;

        public MapDataController(ILogger<MapDataController> logger)
        {
            _logger = logger;
        }

        [HttpGet("layers")]
        public IActionResult GetLayers()
        {
            var username = User.FindFirst("username")?.Value;
            _logger.LogInformation("User {Username} accessed layers endpoint", username);

            var layers = new[]
            {
                new { id = 1, name = "World Cities", type = "Point", url = "https://services.arcgis.com/P3ePLMYs2RVChkJx/arcgis/rest/services/World_Cities/FeatureServer" },
                new { id = 2, name = "World Countries", type = "Polygon", url = "https://services.arcgis.com/P3ePLMYs2RVChkJx/arcgis/rest/services/World_Countries/FeatureServer" },
                new { id = 3, name = "World Rivers", type = "Line", url = "https://services.arcgis.com/P3ePLMYs2RVChkJx/arcgis/rest/services/World_Rivers/FeatureServer" }
            };

            return Ok(new { 
                user = username,
                layers = layers,
                message = "Secured map data accessed successfully!"
            });
        }

        [HttpGet("services")]
        public IActionResult GetServices()
        {
            var username = User.FindFirst("username")?.Value;
            _logger.LogInformation("User {Username} accessed services endpoint", username);

            var services = new[]
            {
                new { name = "World Imagery", type = "Basemap", url = "https://services.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer" },
                new { name = "World Street Map", type = "Basemap", url = "https://services.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer" },
                new { name = "World Topographic Map", type = "Basemap", url = "https://services.arcgisonline.com/ArcGIS/rest/services/World_Topo_Map/MapServer" }
            };

            return Ok(new { 
                user = username,
                services = services,
                message = "Secured services data accessed successfully!"
            });
        }
    }
}