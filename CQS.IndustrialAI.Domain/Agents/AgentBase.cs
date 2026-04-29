// AgentBase.cs 领域基类
namespace CQS.IndustrialAI.Domain.Agents
{
    public abstract class AgentBase
    {
        public string AgentId { get; }
        public string AgentName { get; }
        public string RolePrompt { get; }
        protected List<string> AvailableTools { get; }
        protected readonly IServiceProvider _serviceProvider;

        protected AgentBase(string agentId, string agentName, string rolePrompt, IServiceProvider serviceProvider)
        {
            AgentId = agentId;
            AgentName = agentName;
            RolePrompt = rolePrompt;
            _serviceProvider = serviceProvider;
            AvailableTools = new List<string>();
            InitTools();
        }

        protected abstract void InitTools();
        public abstract Task<AgentResponse> ExecuteAsync(AgentTask task, CancellationToken cancellationToken = default);
        public abstract Task<string> ThinkAsync(string input, CancellationToken cancellationToken = default);
    }

    // Agent任务与响应模型
    public class AgentTask
    {
        public string TaskId { get; set; } = Guid.NewGuid().ToString();
        public string TaskContent { get; set; } = string.Empty;
        public Dictionary<string, object> TaskParams { get; set; } = new();
        public string? ParentTaskId { get; set; }
    }

    public class AgentResponse
    {
        public string TaskId { get; set; } = string.Empty;
        public string AgentId { get; set; } = string.Empty;
        public bool IsSuccess { get; set; }
        public string Result { get; set; } = string.Empty;
        public List<string>? NextStepSuggestions { get; set; }
        public DateTime ExecuteTime { get; set; } = DateTime.Now;
    }
}