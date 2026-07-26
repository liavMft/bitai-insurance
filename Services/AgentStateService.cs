using System;
using BitAi.Insurance.Web.Models;

namespace BitAi.Insurance.Web.Services
{
    public class AgentStateService
    {
        private AgentModel _currentAgent = new AgentModel
        {
            Id = 0,
            Username = string.Empty,
            FirstName = "אורח",
            LastName = "",
            AgentCompany = "לא מחובר",
            CreatedAt = DateTime.UtcNow
        };

        public AgentModel CurrentAgent
        {
            get => _currentAgent;
            private set
            {
                _currentAgent = value;
                NotifyStateChanged();
            }
        }

        public bool IsLoggedIn => CurrentAgent != null && CurrentAgent.Id > 0;

        public event Action? OnChange;

        public void SetCurrentAgent(AgentModel agent)
        {
            CurrentAgent = agent;
        }

        public void Logout()
        {
            CurrentAgent = new AgentModel
            {
                Id = 0,
                Username = string.Empty,
                FirstName = "אורח",
                LastName = "",
                AgentCompany = "לא מחובר"
            };
        }

        private void NotifyStateChanged() => OnChange?.Invoke();
    }
}
