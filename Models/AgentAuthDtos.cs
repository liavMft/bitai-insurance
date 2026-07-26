using System;

namespace BitAi.Insurance.Web.Models
{
    public class AgentLoginDto
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class AgentRegisterDto
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string AgentCompany { get; set; } = string.Empty;
    }

    public class AgentAuthResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public AgentModel? Agent { get; set; }
    }

    public class AgentLoginLogDto
    {
        public long Id { get; set; }
        public long? AgentId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? AgentName { get; set; }
        public string? AgentCompany { get; set; }
        public DateTime LoginTime { get; set; }
        public string? IpAddress { get; set; }
        public bool Success { get; set; }
    }
}
