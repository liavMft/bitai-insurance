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

        private const string PurchasedLeadsSchemaSql = @"
            CREATE TABLE IF NOT EXISTS ""BitAi"".agent_purchased_leads (
                id BIGSERIAL PRIMARY KEY,
                request_id BIGINT NOT NULL,
                agent_name TEXT NOT NULL,
                company_name TEXT,
                purchased_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
                offer_mandatory_amount NUMERIC,
                offer_comprehensive_amount NUMERIC,
                offer_given BOOLEAN DEFAULT FALSE,
                remind_to_callback BOOLEAN DEFAULT FALSE,
                updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
                CONSTRAINT idx_agent_req UNIQUE(request_id, agent_name)
            );

            ALTER TABLE ""BitAi"".agent_purchased_leads
            ADD COLUMN IF NOT EXISTS offer_mandatory_amount NUMERIC,
            ADD COLUMN IF NOT EXISTS offer_comprehensive_amount NUMERIC,
            ADD COLUMN IF NOT EXISTS offer_given BOOLEAN DEFAULT FALSE,
            ADD COLUMN IF NOT EXISTS remind_to_callback BOOLEAN DEFAULT FALSE,
            ADD COLUMN IF NOT EXISTS updated_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP;";

        public AgentController(PostgresDb db, ILogger<AgentController> logger)
        {
            _db = db;
            _logger = logger;
        }

        private static Task EnsurePurchasedLeadsSchemaAsync(System.Data.IDbConnection conn)
        {
            return conn.ExecuteAsync(PurchasedLeadsSchemaSql);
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
                    continuous_insurance_last_3_years as ContinuousInsuranceLast3Years,
                    has_claims_last_3_years as HasClaimsLast3Years,
                    license_revocations_last_3_years as LicenseRevocationsLast3Years,
                    bodily_injury_accidents_last_3_years as BodilyInjuryAccidentsLast3Years,
                    coverage_type as CoverageType, 
                    glass_coverage as GlassCoverage, 
                    roadside_assistance as RoadsideAssistance, 
                    replacement_car as ReplacementCar,
                    preferred_deductible as PreferredDeductible, 
                    notes as Notes,
                    created_at as CreatedAt
                FROM ""BitAi"".car_insurance_requests
                ORDER BY created_at DESC;";

            const string createTableSql = @"
                CREATE TABLE IF NOT EXISTS ""BitAi"".car_insurance_requests (
                    id BIGSERIAL PRIMARY KEY,
                    car_plate_number TEXT NOT NULL,
                    car_year INT,
                    car_manufacturer TEXT,
                    car_model TEXT,
                    car_type TEXT,
                    driver_full_name TEXT NOT NULL,
                    driver_phone TEXT NOT NULL,
                    driver_email TEXT,
                    driver_age INT,
                    license_years INT,
                    claims_last_3_years INT,
                    continuous_insurance_last_3_years BOOLEAN,
                    has_claims_last_3_years BOOLEAN,
                    license_revocations_last_3_years TEXT,
                    bodily_injury_accidents_last_3_years TEXT,
                    coverage_type TEXT NOT NULL,
                    glass_coverage BOOLEAN DEFAULT FALSE,
                    roadside_assistance BOOLEAN DEFAULT FALSE,
                    replacement_car BOOLEAN DEFAULT FALSE,
                    preferred_deductible NUMERIC,
                    notes TEXT,
                    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
                );

                ALTER TABLE ""BitAi"".car_insurance_requests 
                ADD COLUMN IF NOT EXISTS continuous_insurance_last_3_years BOOLEAN,
                ADD COLUMN IF NOT EXISTS has_claims_last_3_years BOOLEAN,
                ADD COLUMN IF NOT EXISTS license_revocations_last_3_years TEXT,
                ADD COLUMN IF NOT EXISTS bodily_injury_accidents_last_3_years TEXT;";

            try
            {
                using var conn = _db.CreateConnection();
                await conn.ExecuteAsync(createTableSql);
                var requests = await conn.QueryAsync<InsuranceRequestDto>(sql);
                return Ok(requests);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{CorrelationId}] Database error in GetActiveRequests", correlationId);
                return Ok(Array.Empty<InsuranceRequestDto>());
            }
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

            if (bid.AnnualPremium <= 0 && (bid.ComprehensivePremium > 0 || bid.MandatoryPremium > 0))
            {
                bid.AnnualPremium = bid.ComprehensivePremium + bid.MandatoryPremium;
            }

            if (bid.AnnualPremium <= 0)
            {
                return BadRequest("Annual premium (or sum of comprehensive & mandatory premiums) must be greater than zero.");
            }

            // Auto calculate monthly payment (12 installments)
            bid.MonthlyPayment = Math.Round(bid.AnnualPremium / 12, 2);

            _logger.LogInformation("[{CorrelationId}] Submitting agent bid for request {RequestId} by {Agent} from {Company} (Comprehensive: {Comp}, Mandatory: {Mand}, Annual: {Premium})",
                correlationId, bid.RequestId, LogSanitizer.Sanitize(bid.AgentName), LogSanitizer.Sanitize(bid.CompanyName), bid.ComprehensivePremium, bid.MandatoryPremium, bid.AnnualPremium);

            const string alterSql = @"
                ALTER TABLE ""BitAi"".insurance_bids 
                ADD COLUMN IF NOT EXISTS comprehensive_premium NUMERIC,
                ADD COLUMN IF NOT EXISTS mandatory_premium NUMERIC;";

            const string sql = @"
                INSERT INTO ""BitAi"".insurance_bids
                (
                    request_id, agent_name, company_name, comprehensive_premium, mandatory_premium, annual_premium, monthly_payment, deductible, policy_summary
                )
                VALUES
                (
                    @RequestId, @AgentName, @CompanyName, @ComprehensivePremium, @MandatoryPremium, @AnnualPremium, @MonthlyPayment, @Deductible, @PolicySummary
                )
                RETURNING id;";

            try
            {
                using var conn = _db.CreateConnection();
                await conn.ExecuteAsync(alterSql);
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
                    comprehensive_premium as ComprehensivePremium,
                    mandatory_premium as MandatoryPremium,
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

        // Registers selected leads as purchased by an agent
        [HttpPost("purchase-leads")]
        public async Task<IActionResult> PurchaseLeads([FromBody] LeadPurchaseRequestDto purchase)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString();

            if (purchase is null || purchase.RequestIds is null || purchase.RequestIds.Count == 0)
            {
                return BadRequest("Select at least one lead to purchase.");
            }

            if (string.IsNullOrWhiteSpace(purchase.AgentName))
            {
                return BadRequest("Agent name is required.");
            }

            _logger.LogInformation("[{CorrelationId}] Purchasing {Count} leads for agent {Agent} from {Company}",
                correlationId, purchase.RequestIds.Count, LogSanitizer.Sanitize(purchase.AgentName), LogSanitizer.Sanitize(purchase.CompanyName));

            const string insertSql = @"
                INSERT INTO ""BitAi"".agent_purchased_leads (request_id, agent_name, company_name)
                VALUES (@RequestId, @AgentName, @CompanyName)
                ON CONFLICT (request_id, agent_name) DO NOTHING;";

            try
            {
                using var conn = _db.CreateConnection();
                await EnsurePurchasedLeadsSchemaAsync(conn);

                int purchasedCount = 0;
                foreach (var reqId in purchase.RequestIds)
                {
                    purchasedCount += await conn.ExecuteAsync(insertSql, new
                    {
                        RequestId = reqId,
                        AgentName = purchase.AgentName,
                        CompanyName = purchase.CompanyName
                    });
                }

                return Ok(new { success = true, purchasedCount, totalRequested = purchase.RequestIds.Count });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{CorrelationId}] Database error during PurchaseLeads", correlationId);
                return BadRequest($"Database error: {ex.Message}");
            }
        }

        // Retrieves list of purchased lead request IDs for a given agent
        [HttpGet("purchased-leads/{agentName}")]
        public async Task<IActionResult> GetPurchasedLeadIds(string agentName)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString();
            _logger.LogInformation("[{CorrelationId}] Fetching purchased lead IDs for agent {Agent}", correlationId, LogSanitizer.Sanitize(agentName));

            const string sql = @"
                SELECT request_id 
                FROM ""BitAi"".agent_purchased_leads 
                WHERE LOWER(agent_name) = LOWER(@AgentName);";

            try
            {
                using var conn = _db.CreateConnection();
                await EnsurePurchasedLeadsSchemaAsync(conn);
                var purchasedIds = await conn.QueryAsync<long>(sql, new { AgentName = agentName });
                return Ok(purchasedIds);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{CorrelationId}] Database error during GetPurchasedLeadIds", correlationId);
                return Ok(Array.Empty<long>());
            }
        }

        // Retrieves full purchased lead rows for a given agent
        [HttpGet("purchased-leads-full/{agentName}")]
        public async Task<IActionResult> GetPurchasedLeadsFull(string agentName)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString();
            _logger.LogInformation("[{CorrelationId}] Fetching full purchased leads for agent {Agent}", correlationId, LogSanitizer.Sanitize(agentName));

            const string sql = @"
                SELECT
                    apl.id as PurchasedLeadId,
                    apl.request_id as RequestId,
                    apl.agent_name as AgentName,
                    apl.company_name as CompanyName,
                    apl.purchased_at as PurchasedAt,
                    apl.offer_mandatory_amount as MandatoryOfferAmount,
                    apl.offer_comprehensive_amount as ComprehensiveOfferAmount,
                    apl.offer_given as OfferGiven,
                    apl.remind_to_callback as RemindToCallBack,
                    apl.updated_at as UpdatedAt,

                    cir.created_at as LeadCreatedAt,
                    cir.car_plate_number as CarPlateNumber,
                    cir.car_year as CarYear,
                    cir.car_manufacturer as CarManufacturer,
                    cir.car_model as CarModel,
                    cir.car_type as CarType,
                    cir.driver_full_name as DriverFullName,
                    cir.driver_phone as DriverPhone,
                    cir.driver_email as DriverEmail,
                    cir.driver_age as DriverAge,
                    cir.license_years as LicenseYears,
                    cir.claims_last_3_years as ClaimsLast3Years,
                    cir.continuous_insurance_last_3_years as ContinuousInsuranceLast3Years,
                    cir.has_claims_last_3_years as HasClaimsLast3Years,
                    cir.license_revocations_last_3_years as LicenseRevocationsLast3Years,
                    cir.bodily_injury_accidents_last_3_years as BodilyInjuryAccidentsLast3Years,
                    cir.coverage_type as CoverageType,
                    cir.glass_coverage as GlassCoverage,
                    cir.roadside_assistance as RoadsideAssistance,
                    cir.replacement_car as ReplacementCar,
                    cir.preferred_deductible as PreferredDeductible,
                    cir.notes as Notes
                FROM ""BitAi"".agent_purchased_leads apl
                INNER JOIN ""BitAi"".car_insurance_requests cir ON cir.id = apl.request_id
                WHERE LOWER(apl.agent_name) = LOWER(@AgentName)
                ORDER BY apl.purchased_at DESC;";

            try
            {
                using var conn = _db.CreateConnection();
                await EnsurePurchasedLeadsSchemaAsync(conn);
                var rows = await conn.QueryAsync<AgentPurchasedLeadDto>(sql, new { AgentName = agentName });
                return Ok(rows);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{CorrelationId}] Database error during GetPurchasedLeadsFull", correlationId);
                return Ok(Array.Empty<AgentPurchasedLeadDto>());
            }
        }

        // Updates offer/callback workflow fields for a purchased lead row
        [HttpPut("purchased-leads/{purchasedLeadId:long}")]
        public async Task<IActionResult> UpdatePurchasedLeadOffer(long purchasedLeadId, [FromBody] UpdatePurchasedLeadOfferDto update)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString();

            if (update is null || string.IsNullOrWhiteSpace(update.AgentName))
            {
                return BadRequest("Agent name is required.");
            }

            const string sql = @"
                UPDATE ""BitAi"".agent_purchased_leads
                SET
                    offer_mandatory_amount = @MandatoryOfferAmount,
                    offer_comprehensive_amount = @ComprehensiveOfferAmount,
                    offer_given = @OfferGiven,
                    remind_to_callback = @RemindToCallBack,
                    updated_at = CURRENT_TIMESTAMP
                WHERE id = @PurchasedLeadId
                  AND LOWER(agent_name) = LOWER(@AgentName)
                RETURNING id;";

            try
            {
                using var conn = _db.CreateConnection();
                await EnsurePurchasedLeadsSchemaAsync(conn);

                var updatedId = await conn.ExecuteScalarAsync<long?>(sql, new
                {
                    PurchasedLeadId = purchasedLeadId,
                    update.AgentName,
                    update.MandatoryOfferAmount,
                    update.ComprehensiveOfferAmount,
                    update.OfferGiven,
                    update.RemindToCallBack
                });

                if (updatedId is null)
                {
                    return NotFound("Purchased lead row not found for this agent.");
                }

                return Ok(new { success = true, id = updatedId.Value });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{CorrelationId}] Database error during UpdatePurchasedLeadOffer for row {PurchasedLeadId}", correlationId, purchasedLeadId);
                return BadRequest($"Database error: {ex.Message}");
            }
        }

        // Helper method to ensure agents and agent_login_logs tables exist and have initial seed data
        private async Task EnsureAuthTablesExistAsync(System.Data.IDbConnection conn)
        {
            const string createTablesSql = @"
                CREATE TABLE IF NOT EXISTS ""BitAi"".agents (
                    id BIGSERIAL PRIMARY KEY,
                    username TEXT UNIQUE NOT NULL,
                    password_hash TEXT NOT NULL,
                    first_name TEXT NOT NULL,
                    last_name TEXT NOT NULL,
                    agent_company TEXT NOT NULL,
                    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
                );

                CREATE TABLE IF NOT EXISTS ""BitAi"".agent_login_logs (
                    id BIGSERIAL PRIMARY KEY,
                    agent_id BIGINT,
                    username TEXT NOT NULL,
                    login_time TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
                    ip_address TEXT,
                    success BOOLEAN DEFAULT TRUE
                );";

            await conn.ExecuteAsync(createTablesSql);

            // Seed sample agents if empty
            var agentCount = await conn.ExecuteScalarAsync<int>(@"SELECT COUNT(*) FROM ""BitAi"".agents;");
            if (agentCount == 0)
            {
                const string seedSql = @"
                    INSERT INTO ""BitAi"".agents (username, password_hash, first_name, last_name, agent_company)
                    VALUES 
                    ('israel', '123456', 'ישראל', 'ישראלי', 'הפניקס'),
                    ('david', '123456', 'דוד', 'כהן', 'הראל'),
                    ('sarah', '123456', 'שרה', 'לוי', 'מנורה מבטחים');";
                await conn.ExecuteAsync(seedSql);
            }
        }

        // Authenticates an agent and logs the attempt into DB
        [HttpPost("auth/login")]
        public async Task<IActionResult> Login([FromBody] AgentLoginDto login)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString();
            var userHostIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

            if (login is null || string.IsNullOrWhiteSpace(login.Username) || string.IsNullOrWhiteSpace(login.Password))
            {
                return BadRequest(new AgentAuthResponseDto { Success = false, Message = "Username and password are required." });
            }

            _logger.LogInformation("[{CorrelationId}] Agent login attempt for username {Username} from IP {IP}",
                correlationId, LogSanitizer.Sanitize(login.Username), userHostIp);

            try
            {
                using var conn = _db.CreateConnection();
                await EnsureAuthTablesExistAsync(conn);

                const string agentSql = @"
                    SELECT 
                        id as Id,
                        username as Username,
                        first_name as FirstName,
                        last_name as LastName,
                        agent_company as AgentCompany,
                        created_at as CreatedAt
                    FROM ""BitAi"".agents
                    WHERE LOWER(username) = LOWER(@Username) AND password_hash = @Password;";

                var agent = await conn.QueryFirstOrDefaultAsync<AgentModel>(agentSql, new
                {
                    Username = login.Username.Trim(),
                    Password = login.Password
                });

                bool success = agent != null;

                const string logSql = @"
                    INSERT INTO ""BitAi"".agent_login_logs (agent_id, username, ip_address, success)
                    VALUES (@AgentId, @Username, @IpAddress, @Success);";

                await conn.ExecuteAsync(logSql, new
                {
                    AgentId = agent?.Id,
                    Username = login.Username.Trim(),
                    IpAddress = userHostIp,
                    Success = success
                });

                if (!success)
                {
                    return Unauthorized(new AgentAuthResponseDto { Success = false, Message = "שם משתמש או סיסמה לא נכונים." });
                }

                return Ok(new AgentAuthResponseDto
                {
                    Success = true,
                    Message = "התחברת בהצלחה!",
                    Agent = agent
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{CorrelationId}] Database error during Login", correlationId);
                return StatusCode(500, new AgentAuthResponseDto { Success = false, Message = $"שגיאת מסד נתונים: {ex.Message}" });
            }
        }

        // Retrieves all registered agents
        [HttpGet("auth/agents")]
        public async Task<IActionResult> GetAllAgents()
        {
            const string sql = @"
                SELECT 
                    id as Id,
                    username as Username,
                    first_name as FirstName,
                    last_name as LastName,
                    agent_company as AgentCompany,
                    created_at as CreatedAt
                FROM ""BitAi"".agents
                ORDER BY first_name ASC;";

            try
            {
                using var conn = _db.CreateConnection();
                await EnsureAuthTablesExistAsync(conn);
                var agents = await conn.QueryAsync<AgentModel>(sql);
                return Ok(agents);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching agents");
                return Ok(Array.Empty<AgentModel>());
            }
        }

        // Retrieves recent login activity logs
        [HttpGet("auth/login-logs")]
        public async Task<IActionResult> GetLoginLogs()
        {
            const string sql = @"
                SELECT 
                    l.id as Id,
                    l.agent_id as AgentId,
                    l.username as Username,
                    COALESCE(a.first_name || ' ' || a.last_name, l.username) as AgentName,
                    COALESCE(a.agent_company, '-') as AgentCompany,
                    l.login_time as LoginTime,
                    l.ip_address as IpAddress,
                    l.success as Success
                FROM ""BitAi"".agent_login_logs l
                LEFT JOIN ""BitAi"".agents a ON l.agent_id = a.id
                ORDER BY l.login_time DESC
                LIMIT 50;";

            try
            {
                using var conn = _db.CreateConnection();
                await EnsureAuthTablesExistAsync(conn);
                var logs = await conn.QueryAsync<AgentLoginLogDto>(sql);
                return Ok(logs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching login logs");
                return Ok(Array.Empty<AgentLoginLogDto>());
            }
        }

        // Registers a new agent
        [HttpPost("auth/register")]
        public async Task<IActionResult> RegisterAgent([FromBody] AgentRegisterDto reg)
        {
            if (reg is null || string.IsNullOrWhiteSpace(reg.Username) || string.IsNullOrWhiteSpace(reg.Password) ||
                string.IsNullOrWhiteSpace(reg.FirstName) || string.IsNullOrWhiteSpace(reg.LastName) || string.IsNullOrWhiteSpace(reg.AgentCompany))
            {
                return BadRequest("All registration fields are required.");
            }

            const string sql = @"
                INSERT INTO ""BitAi"".agents (username, password_hash, first_name, last_name, agent_company)
                VALUES (@Username, @Password, @FirstName, @LastName, @AgentCompany)
                RETURNING id;";

            try
            {
                using var conn = _db.CreateConnection();
                await EnsureAuthTablesExistAsync(conn);
                var id = await conn.ExecuteScalarAsync<long>(sql, reg);
                return Ok(new { success = true, id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering agent");
                return BadRequest($"Database error: {ex.Message}");
            }
        }
    }
}
