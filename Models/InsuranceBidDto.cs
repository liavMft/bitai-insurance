namespace BitAi.Insurance.Web.Models
{
    public class InsuranceBidDto
    {
        public long Id { get; set; }
        public long RequestId { get; set; }
        public string AgentName { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public decimal ComprehensivePremium { get; set; }
        public decimal MandatoryPremium { get; set; }
        public decimal AnnualPremium { get; set; }
        public decimal MonthlyPayment { get; set; }
        public decimal Deductible { get; set; }
        public string? PolicySummary { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
