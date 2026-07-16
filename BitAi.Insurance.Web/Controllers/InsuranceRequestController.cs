using BitAi.Insurance.Web.Data;
using BitAi.Insurance.Web.Helpers;
using BitAi.Insurance.Web.Models;
using Dapper;
using Microsoft.AspNetCore.Mvc;

namespace BitAi.Insurance.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InsuranceRequestController : ControllerBase
    {
        private readonly PostgresDb _db;
        private readonly ILogger<InsuranceRequestController> _logger;

        public InsuranceRequestController(PostgresDb db, ILogger<InsuranceRequestController> logger)
        {
            _db = db;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] InsuranceRequestDto request)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString();

            if (request is null)
            {
                _logger.LogWarning("[{CorrelationId}] Insurance request received with null body", correlationId);
                return BadRequest("Request body is required.");
            }

            if (string.IsNullOrWhiteSpace(request.CarPlateNumber))
            {
                _logger.LogWarning("[{CorrelationId}] Insurance request missing car plate number", correlationId);
                return BadRequest("Car plate number is required.");
            }

            if (string.IsNullOrWhiteSpace(request.DriverFullName) || string.IsNullOrWhiteSpace(request.DriverPhone))
            {
                _logger.LogWarning("[{CorrelationId}] Insurance request missing driver full name or phone. Plate: {Plate}",
                    correlationId, LogSanitizer.Sanitize(request.CarPlateNumber));
                return BadRequest("Driver full name and phone are required.");
            }

            if (string.IsNullOrWhiteSpace(request.CoverageType))
            {
                _logger.LogWarning("[{CorrelationId}] Insurance request missing coverage type. Plate: {Plate}",
                    correlationId, LogSanitizer.Sanitize(request.CarPlateNumber));
                return BadRequest("Coverage type is required.");
            }

            _logger.LogInformation("[{CorrelationId}] Saving insurance request for plate {Plate}, driver {Driver}, coverage {Coverage}",
                correlationId, LogSanitizer.Sanitize(request.CarPlateNumber), LogSanitizer.Sanitize(request.DriverFullName), LogSanitizer.Sanitize(request.CoverageType));

            const string sql = @"
                INSERT INTO ""BitAi"".car_insurance_requests
                (
                    car_plate_number, car_year, car_manufacturer, car_model, car_type,
                    driver_full_name, driver_phone, driver_email, driver_age, license_years, claims_last_3_years,
                    coverage_type, glass_coverage, roadside_assistance, replacement_car,
                    preferred_deductible, notes
                )
                VALUES
                (
                    @CarPlateNumber, @CarYear, @CarManufacturer, @CarModel, @CarType,
                    @DriverFullName, @DriverPhone, @DriverEmail, @DriverAge, @LicenseYears, @ClaimsLast3Years,
                    @CoverageType, @GlassCoverage, @RoadsideAssistance, @ReplacementCar,
                    @PreferredDeductible, @Notes
                )
                RETURNING id;";

            using var conn = _db.CreateConnection();
            var id = await conn.ExecuteScalarAsync<long>(sql, request);

            _logger.LogInformation("[{CorrelationId}] Insurance request saved successfully. ID: {Id}, Plate: {Plate}",
                correlationId, id, LogSanitizer.Sanitize(request.CarPlateNumber));

            return Ok(new { success = true, id });
        }
    }
}
