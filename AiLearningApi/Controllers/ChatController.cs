using AiLearningApi.Application.Abstraction.Services;
using AiLearningApi.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AiLearningApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService;

    public ChatController(IChatService chatService)
    {
        _chatService = chatService;
    }

    [HttpPost]
    public async Task<ActionResult<ChatResponse>> SendMessage([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        var response = await _chatService.GetResponseAsync(request.Message, request.ConversationId, cancellationToken);
        return Ok(response);
    }

    [HttpPost("stream")]
    public async Task StreamMessage([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Append("X-Accel-Buffering", "no");
        await foreach (var chunk in _chatService.StreamResponseAsync(request.Message, request.ConversationId, cancellationToken))
        {
            var data = JsonSerializer.Serialize(chunk);
            await Response.WriteAsync($"data: {data}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
        await Response.WriteAsync("event: done\ndata: [DONE]\n\n", cancellationToken);
    }

    [HttpPost("inventoryusingmanualtool")]
    public async Task<ActionResult<object>> GetManualToolMaterialInventory([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        //Ex: get inventory of DP-100
        var inventory = await _chatService.GetManualToolResponseAsync(request.Message, cancellationToken);
        return Ok(inventory);
    }

    [HttpPost("inventoryusingautoinvoke")]
    public async Task<ActionResult<object>> GetAutoInvokeToolMaterialInventory([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        var inventory = await _chatService.GetAutoInvokeToolResponseAsync(request.Message, cancellationToken);
        return Ok(inventory);
    }

    [HttpPost("inventoryusingmultitool")]
    public async Task<ActionResult<object>> GetMultiToolMaterialInventory([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        // EX1: Give me the details of DP-100
        // EX2: Give me the inventory of DP-100
        var inventory = await _chatService.GetMultiToolResponseAsync(request.Message, cancellationToken);
        return Ok(inventory);
    }

    [HttpPost("human-approval")]
    public async Task<IActionResult> HumanApproval([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        var response = await _chatService.GetHumanApprovalToolResponseAsync(request.Message, cancellationToken);
        return Ok(response);
    }

    [HttpPost("structured-output")]
    public async Task<IActionResult> StructuredOutput([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        var response = await _chatService.GetStructuredEmployeeResponseAsync(request.Message, cancellationToken);
        return Ok(response);
    }
}