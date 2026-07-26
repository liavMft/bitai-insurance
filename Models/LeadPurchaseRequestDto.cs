using System.Collections.Generic;

namespace BitAi.Insurance.Web.Models
{
    public class LeadPurchaseRequestDto
    {
        public string AgentName { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public List<long> RequestIds { get; set; } = new();
    }
}
