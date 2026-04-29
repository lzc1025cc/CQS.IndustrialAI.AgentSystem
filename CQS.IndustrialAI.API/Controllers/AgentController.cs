// AgentController.cs
using Microsoft.AspNetCore.Mvc;
using CQS.IndustrialAI.Domain.Agents;
using CQS.IndustrialAI.Application.Dtos;

namespace CQS.IndustrialAI.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AgentController : ControllerBase
    {
        private readonly CoordinatorAgent _coordinatorAgent;
        private readonly ILogger<AgentController> _logger;

        public AgentController(CoordinatorAgent coordinatorAgent, ILogger<AgentController> logger)
        {
            _coordinatorAgent = coordinatorAgent;
            _logger = logger;
        }

        /// <summary>
        /// 执行多Agent协同任务
        /// </summary>
        [HttpPost("execute")]
        public async Task<IActionResult> ExecuteTaskAsync([FromBody] AgentTaskRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var task = new AgentTask
                {
                    TaskContent = request.TaskContent,
                    TaskParams = request.TaskParams ?? new Dictionary<string, object>()
                };
                var response = await _coordinatorAgent.ExecuteAsync(task, cancellationToken);
                return Ok(new ApiResponse<AgentResponse>(response));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Agent任务执行异常");
                return BadRequest(new ApiResponse<AgentResponse>(false, "任务执行失败：" + ex.Message, null));
            }
        }

        /// <summary>
        /// 获取可用Agent列表
        /// </summary>
        [HttpGet("list")]
        public IActionResult GetAgentListAsync()
        {
            var agents = new List<object>
            {
                new { AgentId = "scheduling_001", AgentName = "排程决策Agent", Description = "APS智能排程、产线调度优化" },
                new { AgentId = "maintenance_001", AgentName = "设备运维Agent", Description = "预测性维护、故障预警、根因分析" },
                new { AgentId = "quality_001", AgentName = "质量管控Agent", Description = "质量异常检测、溯源分析、工艺优化" },
                new { AgentId = "document_001", AgentName = "文档生成Agent", Description = "工业文档、报告、作业指导书生成" },
                new { AgentId = "retrieval_001", AgentName = "数据检索Agent", Description = "工业知识检索、自然语言数据分析" },
                new { AgentId = "coordinator_001", AgentName = "全局协调Agent", Description = "任务拆解、多Agent协同管理" }
            };
            return Ok(new ApiResponse<IEnumerable<object>>(agents));
        }
    }

    // 通用请求/响应模型
    public class AgentTaskRequest
    {
        public string TaskContent { get; set; } = string.Empty;
        public Dictionary<string, object>? TaskParams { get; set; }
    }

    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public T? Data { get; set; }

        public ApiResponse(T data)
        {
            Success = true;
            Data = data;
        }

        public ApiResponse(bool success, string message, T? data)
        {
            Success = success;
            Message = message;
            Data = data;
        }
    }
}