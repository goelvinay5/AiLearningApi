using AiLearningApi.Application.Abstraction.Services;
using AiLearningApi.Application.Services;
using AiLearningApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace AiLearningApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApprovalController : ControllerBase
{
    private readonly IApprovalService _approvalService;
    public ApprovalController(IApprovalService approvalService)
    {
        _approvalService = approvalService;
    }

    // GET: api/approval/pending
    [HttpGet("pending")]
    public async Task<IActionResult> GetPending(CancellationToken cancellationToken)
    {
        var requests = await _approvalService.GetPendingAsync(cancellationToken);
        var response = requests.Select(ApprovalRequestResponse.FromEntity).ToList();
        return Ok(response);
    }

    // GET: api/approval/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var request = await _approvalService.GetByIdAsync(id, cancellationToken);
        if (request is null)
        {
            return NotFound(new
            {
                Message = "Approval request not found."
            });
        }
        return Ok(ApprovalRequestResponse.FromEntity(request));
    }

    // POST: api/approval/{id}/approve
    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var decidedBy = User.Identity?.Name ?? "demo-user";
            var request = await _approvalService.ApproveAsync(id, decidedBy, cancellationToken);
            return Ok(ApprovalRequestResponse.FromEntity(request));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { Message = ex.Message });
        }
    }

    // POST: api/approval/{id}/reject
    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var decidedBy = User.Identity?.Name ?? "demo-user";
            var request = await _approvalService.RejectAsync(id, decidedBy, cancellationToken);
            return Ok(ApprovalRequestResponse.FromEntity(request));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { Message = ex.Message });
        }
    }

    // POST: api/approval/{id}/execute
    [HttpPost("{id:guid}/execute")]
    public async Task<IActionResult> Execute(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var request = await _approvalService.ExecuteApprovedAsync(id, cancellationToken);
            return Ok(ApprovalRequestResponse.FromEntity(request));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { Message = ex.Message });
        }
    }
}