using AiLearningApi.Domain.Entities;

namespace AiLearningApi.Models;

public class ApprovalRequestResponse
{
    public Guid Id { get; set; }
    public string ToolName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string RequestedBy { get; set; } = string.Empty;
    public string? DecidedBy { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? DecidedAtUtc { get; set; }
    public DateTimeOffset? ExecutedAtUtc { get; set; }
    public string? ResultJson { get; set; }
    public string? FailureReason { get; set; }

    public static ApprovalRequestResponse FromEntity(
        ApprovalRequest request)
    {
        return new ApprovalRequestResponse
        {
            Id = request.Id,
            ToolName = request.ToolName,
            Description = request.Description,
            Status = request.Status.ToString(),
            RequestedBy = request.RequestedBy,
            DecidedBy = request.DecidedBy,
            CreatedAtUtc = request.CreatedAtUtc,
            DecidedAtUtc = request.DecidedAtUtc,
            ExecutedAtUtc = request.ExecutedAtUtc,
            ResultJson = request.ResultJson,
            FailureReason = request.FailureReason
        };
    }
}