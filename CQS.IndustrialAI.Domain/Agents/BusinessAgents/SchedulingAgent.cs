// SchedulingAgent.cs
using CQS.IndustrialAI.Domain.Agents;
using CQS.IndustrialAI.Application.AlgorithmServices;

namespace CQS.IndustrialAI.Domain.Agents.BusinessAgents
{
    public class SchedulingAgent : AgentBase
    {
        public SchedulingAgent(IServiceProvider serviceProvider)
            : base(
                agentId: "scheduling_001",
                agentName: "排程决策Agent",
                rolePrompt: "你是工业制造领域高级计划排程专家，精通APS智能排程算法，负责基于订单、产能、物料、设备、人员数据实现全局最优生产排程，支持订单变更、设备故障的动态重排，输出可执行的生产工单与排程方案，所有输出必须符合离散制造行业规范，具备可落地性。",
                serviceProvider: serviceProvider)
        {
        }

        protected override void InitTools()
        {
            AvailableTools.Add("APS智能优化算法");
            AvailableTools.Add("产线设备调度算法");
            AvailableTools.Add("MOM生产数据查询工具");
        }

        public override async Task<AgentResponse> ExecuteAsync(AgentTask task, CancellationToken cancellationToken = default)
        {
            // 1. 思考推理环节（长链推理）
            var thinkResult = await ThinkAsync(task.TaskContent, cancellationToken);

            // 2. 调用APS算法服务
            var apsService = _serviceProvider.GetRequiredService<IAPSScheduleService>();
            var scheduleParams = task.TaskParams.TryGetValue("ScheduleParams", out var param)
                ? param as ScheduleParamDto
                : new ScheduleParamDto();

            var scheduleResult = await apsService.GeneticOptimizeScheduleAsync(scheduleParams, cancellationToken);

            // 3. 封装返回结果
            return new AgentResponse
            {
                TaskId = task.TaskId,
                AgentId = AgentId,
                IsSuccess = scheduleResult.IsSuccess,
                Result = $"排程推理结论：{thinkResult}\n排程方案结果：{scheduleResult.SchedulePlanJson}",
                NextStepSuggestions = new List<string> { "下发排程方案至MOM系统", "同步物料需求至WMS系统", "监控排程执行进度" }
            };
        }

        public override async Task<string> ThinkAsync(string input, CancellationToken cancellationToken = default)
        {
            // 调用大模型实现长链推理
            var modelService = _serviceProvider.GetRequiredService<IIndustrialModelService>();
            var prompt = $"{RolePrompt}\n用户需求：{input}\n请输出你的推理过程与核心决策逻辑，分步骤说明。";
            return await modelService.ChatAsync(prompt, cancellationToken);
        }
    }
}