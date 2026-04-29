// CoordinatorAgent.cs
using CQS.IndustrialAI.Domain.Agents;

namespace CQS.IndustrialAI.Domain.Agents
{
    public class CoordinatorAgent : AgentBase
    {
        private readonly Dictionary<string, AgentBase> _businessAgents;

        public CoordinatorAgent(IServiceProvider serviceProvider, IEnumerable<AgentBase> businessAgents)
            : base(
                agentId: "coordinator_001",
                agentName: "全局协调Agent",
                rolePrompt: "你是工业制造多智能体系统的全局协调者，负责拆解用户复杂工业任务，路由至对应的业务Agent执行，仲裁多Agent执行冲突，校验执行结果，实现全流程闭环管理，确保任务符合工业场景合规要求与业务目标。",
                serviceProvider: serviceProvider)
        {
            _businessAgents = businessAgents.ToDictionary(a => a.AgentId, a => a);
        }

        protected override void InitTools()
        {
            AvailableTools.Add("任务拆解工具");
            AvailableTools.Add("Agent路由工具");
            AvailableTools.Add("结果校验工具");
            AvailableTools.Add("合规审计工具");
        }

        public override async Task<AgentResponse> ExecuteAsync(AgentTask task, CancellationToken cancellationToken = default)
        {
            // 1. 任务拆解与路由规划
            var routePlan = await ThinkAsync(task.TaskContent, cancellationToken);
            var targetAgentIds = ParseTargetAgents(routePlan);

            // 2. 串行/并行调用业务Agent
            var executeResults = new List<AgentResponse>();
            foreach (var agentId in targetAgentIds)
            {
                if (_businessAgents.TryGetValue(agentId, out var agent))
                {
                    var subTask = new AgentTask
                    {
                        TaskContent = task.TaskContent,
                        TaskParams = task.TaskParams,
                        ParentTaskId = task.TaskId
                    };
                    var result = await agent.ExecuteAsync(subTask, cancellationToken);
                    executeResults.Add(result);
                }
            }

            // 3. 结果聚合与合规校验
            var finalResult = AggregateResults(executeResults);
            var complianceCheck = await ComplianceCheckAsync(finalResult, cancellationToken);

            return new AgentResponse
            {
                TaskId = task.TaskId,
                AgentId = AgentId,
                IsSuccess = complianceCheck.IsPass,
                Result = complianceCheck.IsPass ? finalResult : $"合规校验不通过：{complianceCheck.FailReason}",
                NextStepSuggestions = executeResults.SelectMany(r => r.NextStepSuggestions ?? new List<string>()).Distinct().ToList()
            };
        }

        public override async Task<string> ThinkAsync(string input, CancellationToken cancellationToken = default)
        {
            var modelService = _serviceProvider.GetRequiredService<IIndustrialModelService>();
            var agentList = string.Join("、", _businessAgents.Values.Select(a => $"{a.AgentName}({a.AgentId})：{a.RolePrompt}"));
            var prompt = $"{RolePrompt}\n当前可用业务Agent列表：{agentList}\n用户任务：{input}\n请输出任务拆解步骤、需要调用的Agent ID列表、执行顺序。";
            return await modelService.ChatAsync(prompt, cancellationToken);
        }

        // 辅助方法：解析目标Agent、结果聚合、合规校验
        private List<string> ParseTargetAgents(string routePlan)
        {
            // 简化实现，实际可通过大模型输出结构化JSON解析
            return _businessAgents.Keys.ToList();
        }

        private string AggregateResults(List<AgentResponse> results)
        {
            return string.Join("\n\n", results.Select(r => $"【{r.AgentName}执行结果】\n{r.Result}"));
        }

        private async Task<ComplianceResult> ComplianceCheckAsync(string content, CancellationToken cancellationToken)
        {
            var complianceService = _serviceProvider.GetRequiredService<IComplianceService>();
            return await complianceService.CheckAsync(content, cancellationToken);
        }
    }

    public class ComplianceResult
    {
        public bool IsPass { get; set; }
        public string? FailReason { get; set; }
    }
}