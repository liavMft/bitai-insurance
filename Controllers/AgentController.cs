using BitAi.Insurance.Web.Data;
using BitAi.Insurance.Web.Helpers;
using BitAi.Insurance.Web.Models;
using Dapper;
using Microsoft.AspNetCore.Mvc;

namespace BitAi.Insurance.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AgentController : ControllerBase
    {
        private readonly PostgresDb _db;
        private readonly ILogger<AgentController> _logger;

        public AgentController(PostgresDb db, ILogger<AgentController> logger)
        {
            _db = db;
            _logger = logger;
        }

        // Retrieves all quote requests for the agent dashboard
        [HttpGet("requests")]
        public async Task<IActionResult> GetActiveRequests()
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString();
            _logger.LogInformation("[{CorrelationId}] Fetching active insurance requests for agent dashboard", correlationId);

            const string sql = @"
                SELECT 
                    id as Id,
                    car_plate_number as CarPlateNumber, 
                    car_year as CarYear, 
                    car_manufacturer as CarManufacturer, 
                    car_model as CarModel, 
                    car_type as CarType,
                    driver_full_name as DriverFullName, 
                    driver_phone as DriverPhone, 
                    driver_email as DriverEmail, 
                    driver_age as DriverAge, 
                    license_years as LicenseYears, 
                    claims_last_3_years as ClaimsLast3Years,
                    coverage_type as CoverageType, 
                    glass_coverage as GlassCoverage, 
                    roadside_assistance as RoadsideAssistance, 
                    replacement_car as ReplacementCar,
                    preferred_deductible as PreferredDeductible, 
                    notes as Notes,
                    created_at as CreatedAt
                FROM ""BitAi"".car_insurance_requests
                ORDER BY created_at DESC;";

            using var conn = _db.CreateConnection();
            var requests = await conn.QueryAsync<InsuranceRequestDto>(sql);

            return Ok(requests);
        }

        // Submits a bid from an agent for a specific request
        [HttpPost("bid")]
        public async Task<IActionResult> SubmitBid([FromBody] InsuranceBidDto bid)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString();

            if (bid is null)
            {
                return BadRequest("Bid details are required.");
            }

            if (bid.RequestId <= 0)
            {
                return BadRequest("Invalid request ID.");
            }

            if (string.IsNullOrWhiteSpace(bid.AgentName) || string.IsNullOrWhiteSpace(bid.CompanyName))
            {
                return BadRequest("Agent name and Company name are required.");
            }

            if (bid.AnnualPremium <= 0)
            {
                return BadRequest("Annual premium must be greater than zero.");
            }

            // Auto calculate monthly payment (12 installments)
            bid.MonthlyPayment = Math.Round(bid.AnnualPremium / 12, 2);

            _logger.LogInformation("[{CorrelationId}] Submitting agent bid for request {RequestId} by {Agent} from {Company} (Premium: {Premium})",
                correlationId, bid.RequestId, LogSanitizer.Sanitize(bid.AgentName), LogSanitizer.Sanitize(bid.CompanyName), bid.AnnualPremium);

            const string sql = @"
                INSERT INTO ""BitAi"".insurance_bids
                (
                    request_id, agent_name, company_name, annual_premium, monthly_payment, deductible, policy_summary
                )
                VALUES
                (
                    @RequestId, @AgentName, @CompanyName, @AnnualPremium, @MonthlyPayment, @Deductible, @PolicySummary
                )
                RETURNING id;";

            try
            {
                using var conn = _db.CreateConnection();
                var id = await conn.ExecuteScalarAsync<long>(sql, bid);
                return Ok(new { success = true, id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{CorrelationId}] Database error during SubmitBid", correlationId);
                return BadRequest($"Database error: {ex.Message}\n{ex.StackTrace}");
            }
        }

        // Retrieves all bids for a specific request
        [HttpGet("request/{requestId}/bids")]
        public async Task<IActionResult> GetBidsForRequest(long requestId)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString();
            _logger.LogInformation("[{CorrelationId}] Fetching bids for request {RequestId}", correlationId, requestId);

            const string sql = @"
                SELECT 
                    id as Id,
                    request_id as RequestId,
                    agent_name as AgentName,
                    company_name as CompanyName,
                    annual_premium as AnnualPremium,
                    monthly_payment as MonthlyPayment,
                    deductible as Deductible,
                    policy_summary as PolicySummary,
                    created_at as CreatedAt
                FROM ""BitAi"".insurance_bids
                WHERE request_id = @RequestId
                ORDER BY annual_premium ASC;";

            using var conn = _db.CreateConnection();
            var bids = await conn.QueryAsync<InsuranceBidDto>(sql, new { RequestId = requestId });

            return Ok(bids);
        }
    }
}
