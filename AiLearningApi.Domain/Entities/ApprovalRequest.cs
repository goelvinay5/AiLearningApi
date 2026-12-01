namespace AiLearningApi.Domain.Entities;

public class ApprovalRequest
{
    public Guid Id { get; set; }

    public string ToolName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    // Original tool arguments, stored as JSON.
    public string PayloadJson { get; set; } = string.Empty;

    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;

    public string RequestedBy { get; set; } = string.Empty;

    public string? DecidedBy { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? DecidedAtUtc { get; set; }

    public DateTimeOffset? ExecutedAtUtc { get; set; }

    public string? ResultJson { get; set; }

    public string? FailureReason { get; set; }
}