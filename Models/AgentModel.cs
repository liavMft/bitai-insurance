using System;

namespace BitAi.Insurance.Web.Models
{
    public class AgentModel
    {
        public long Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string AgentCompany { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        public string FullName => $"{FirstName} {LastName}".Trim();
    }
}
