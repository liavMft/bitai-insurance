using BitAi.Insurance.Web.Helpers;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace BitAi.Insurance.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VehicleController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<VehicleController> _logger;

        public VehicleController(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<VehicleController> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpGet("{plate}")]
        public async Task<IActionResult> GetByPlate(string plate)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString();

            if (string.IsNullOrWhiteSpace(plate))
            {
                _logger.LogWarning("[{CorrelationId}] Vehicle lookup called with empty plate", correlationId);
                return BadRequest("Plate is required.");
            }

            var baseUrl = _configuration["VehicleApi:BaseUrl"];
            var resourceId = _configuration["VehicleApi:ResourceId"];

            if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(resourceId))
            {
                _logger.LogError("[{CorrelationId}] Vehicle API configuration is missing (BaseUrl or ResourceId)", correlationId);
                return StatusCode(500, "Vehicle API configuration is missing.");
            }

            var url = $"{baseUrl}?resource_id={resourceId}&limit=1&q={Uri.EscapeDataString(plate)}";
            _logger.LogInformation("[{CorrelationId}] Fetching vehicle data for plate {Plate}", correlationId, LogSanitizer.Sanitize(plate));

            HttpResponseMessage response;
            try
            {
                var client = _httpClientFactory.CreateClient();
                response = await client.GetAsync(url);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{CorrelationId}] External vehicle API call failed for plate {Plate}", correlationId, LogSanitizer.Sanitize(plate));
                return StatusCode(502, "Failed to connect to vehicle data service.");
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("[{CorrelationId}] Vehicle API returned non-success status {Status} for plate {Plate}",
                    correlationId, (int)response.StatusCode, LogSanitizer.Sanitize(plate));
                return StatusCode((int)response.StatusCode, "Failed to fetch vehicle data.");
            }

            var json = await response.Content.ReadAsStringAsync();

            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (!root.TryGetProperty("result", out var result) ||
                    !result.TryGetProperty("records", out var records) ||
                    records.GetArrayLength() == 0)
                {
                    _logger.LogInformation("[{CorrelationId}] No vehicle found for plate {Plate}", correlationId, LogSanitizer.Sanitize(plate));
                    return NotFound(new { found = false });
                }

                var rec = records[0];

                string? manufacturer = rec.TryGetProperty("tozeret_nm", out var m) ? m.GetString() : null;
                string? model = rec.TryGetProperty("kinuy_mishari", out var mo) ? mo.GetString() : null;
                int? year = rec.TryGetProperty("shnat_yitzur", out var y) && y.TryGetInt32(out var yy) ? yy : null;
                string? type = rec.TryGetProperty("sug_rechev_nm", out var t) ? t.GetString() : null;

                _logger.LogInformation("[{CorrelationId}] Vehicle found for plate {Plate}: {Manufacturer} {Model} ({Year})",
                    correlationId, LogSanitizer.Sanitize(plate), LogSanitizer.Sanitize(manufacturer), LogSanitizer.Sanitize(model), year);

                return Ok(new
                {
                    found = true,
                    plate,
                    manufacturer,
                    model,
                    year,
                    type
                });
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "[{CorrelationId}] Failed to parse vehicle API response for plate {Plate}", correlationId, LogSanitizer.Sanitize(plate));
                return StatusCode(502, "Invalid response from vehicle data service.");
            }
        }
    }
}
