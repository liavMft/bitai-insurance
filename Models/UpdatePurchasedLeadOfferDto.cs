namespace BitAi.Insurance.Web.Models
{
    public class UpdatePurchasedLeadOfferDto
    {
        public string AgentName { get; set; } = string.Empty;
        public decimal? MandatoryOfferAmount { get; set; }
        public decimal? ComprehensiveOfferAmount { get; set; }
        public bool OfferGiven { get; set; }
        public bool RemindToCallBack { get; set; }
    }
}
