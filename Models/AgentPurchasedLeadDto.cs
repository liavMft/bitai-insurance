namespace BitAi.Insurance.Web.Models
{
    public class AgentPurchasedLeadDto
    {
        public long PurchasedLeadId { get; set; }
        public long RequestId { get; set; }
        public string AgentName { get; set; } = string.Empty;
        public string? CompanyName { get; set; }
        public DateTime PurchasedAt { get; set; }
        public DateTime LeadCreatedAt { get; set; }

        public string? CarPlateNumber { get; set; }
        public int? CarYear { get; set; }
        public string? CarManufacturer { get; set; }
        public string? CarModel { get; set; }
        public string? CarType { get; set; }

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

        public string? CoverageType { get; set; }
        public bool GlassCoverage { get; set; }
        public bool RoadsideAssistance { get; set; }
        public bool ReplacementCar { get; set; }
        public decimal? PreferredDeductible { get; set; }
        public string? Notes { get; set; }

        public decimal? MandatoryOfferAmount { get; set; }
        public decimal? ComprehensiveOfferAmount { get; set; }
        public bool OfferGiven { get; set; }
        public bool RemindToCallBack { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
