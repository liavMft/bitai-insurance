namespace BitAi.Insurance.Web.Models
{
    public class InsuranceRequestDto
    {
        // Primary Key & Metadata
        public long Id { get; set; }
        public DateTime CreatedAt { get; set; }

        // Step 1 - פרטי הרכב
        public string? CarPlateNumber { get; set; }
        public int? CarYear { get; set; }
        public string? CarManufacturer { get; set; }
        public string? CarModel { get; set; }
        public string? CarType { get; set; }

        // Step 2 - פרטי הנהג
        public string? DriverFullName { get; set; }
        public string? DriverPhone { get; set; }
        public string? DriverEmail { get; set; }
        public int? DriverAge { get; set; }
        public int? LicenseYears { get; set; }
        public int? ClaimsLast3Years { get; set; }
        public bool? ContinuousInsuranceLast3Years { get; set; }
        public bool? HasClaimsLast3Years { get; set; }
        public string? LicenseRevocationsLast3Years { get; set; }
        public string? BodilyInjuryAccidentsLast3Years { get; set; }

        // Step 3 - פרטי הביטוח המבוקש
        public string? CoverageType { get; set; }
        public bool GlassCoverage { get; set; }
        public bool RoadsideAssistance { get; set; }
        public bool ReplacementCar { get; set; }
        public decimal? PreferredDeductible { get; set; }
        public string? Notes { get; set; }
    }
}
