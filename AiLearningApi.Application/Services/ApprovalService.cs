using AiLearningApi.Application.Abstraction;
using AiLearningApi.Application.Abstraction.Services;
using AiLearningApi.Domain.Entities;
using System.Text.Json;
using AiLearningApi.Application.Models;

namespace AiLearningApi.Application.Services;

public class ApprovalService : IApprovalService
{
    private readonly IApprovalStore _approvalStore;
    private readonly IUnitOfWork _unitOfWork;
    private static readonly SemaphoreSlim _decisionLock = new(1, 1);

    public ApprovalService(IApprovalStore approvalStore, IUnitOfWork unitOfWork)
    {
        _approvalStore = approvalStore;
        _unitOfWork = unitOfWork;
    }

    public async Task<ApprovalRequest> CreatePendingAsync(string toolName, string description, object payload, string requestedBy, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toolName);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(payload);
        var approvalRequest = new ApprovalRequest
        {
            Id = Guid.NewGuid(),
            ToolName = toolName,
            Description = description,
            PayloadJson = JsonSerializer.Serialize(payload),
            Status = ApprovalStatus.Pending,
            RequestedBy = requestedBy,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        await _approvalStore.CreateAsync(approvalRequest, cancellationToken);
        return approvalRequest;
    }

    public Task<ApprovalRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _approvalStore.GetByIdAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<ApprovalRequest>> GetPendingAsync(CancellationToken cancellationToken)
    {
        var requests = await _approvalStore.GetAllAsync(cancellationToken);
        return requests
            .Where(x => x.Status == ApprovalStatus.Pending)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToList();
    }

    public async Task<ApprovalRequest> ApproveAsync(Guid id, string decidedBy, CancellationToken cancellationToken)
    {
        await _decisionLock.WaitAsync(cancellationToken);
        try
        {
            var request = await _approvalStore.GetByIdAsync(id, cancellationToken);
            if (request is null)
            {
                throw new KeyNotFoundException($"Approval request {id} was not found.");
            }
            if (request.Status != ApprovalStatus.Pending)
            {
                throw new InvalidOperationException($"Approval request cannot be approved because its current status is {request.Status}.");
            }
            request.Status = ApprovalStatus.Approved;
            request.DecidedBy = decidedBy;
            request.DecidedAtUtc = DateTimeOffset.UtcNow;
            await _approvalStore.UpdateAsync(request, cancellationToken);
            return request;
        }
        finally
        {
            _decisionLock.Release();
        }
    }

    public async Task<ApprovalRequest> RejectAsync(Guid id, string decidedBy, CancellationToken cancellationToken)
    {
        await _decisionLock.WaitAsync(cancellationToken);
        try
        {
            var request = await _approvalStore.GetByIdAsync(id, cancellationToken);
            if (request is null)
            {
                throw new KeyNotFoundException($"Approval request {id} was not found.");
            }
            if (request.Status != ApprovalStatus.Pending)
            {
                throw new InvalidOperationException($"Approval request cannot be rejected because its current status is {request.Status}.");
            }
            request.Status = ApprovalStatus.Rejected;
            request.DecidedBy = decidedBy;
            request.DecidedAtUtc = DateTimeOffset.UtcNow;
            await _approvalStore.UpdateAsync(request, cancellationToken);
            return request;
        }
        finally
        {
            _decisionLock.Release();
        }
    }

    public async Task<ApprovalRequest> ExecuteApprovedAsync(Guid id, CancellationToken cancellationToken)
    {
        await _decisionLock.WaitAsync(cancellationToken);
        try
        {
            var request = await _approvalStore.GetByIdAsync(id, cancellationToken);
            if (request is null)
            {
                throw new KeyNotFoundException($"Approval request {id} was not found.");
            }
            if (request.Status != ApprovalStatus.Approved)
            {
                throw new InvalidOperationException("Only approved requests can be executed.");
            }
            try
            {
                if (request.ToolName != "UpdateInventory")
                {
                    throw new NotSupportedException($"Tool {request.ToolName} is not supported.");
                }
                var payload = JsonSerializer.Deserialize<UpdateInventoryPayload>(request.PayloadJson);
                if (payload is null || string.IsNullOrWhiteSpace(payload.MaterialNumber))
                {
                    throw new InvalidOperationException("Invalid inventory update payload.");
                }
                await _unitOfWork.InventoryRepository.UpdateQuantityAsync(payload.MaterialNumber, payload.NewQuantity, cancellationToken);
                request.Status = ApprovalStatus.Executed;
                request.ExecutedAtUtc = DateTimeOffset.UtcNow;
                request.ResultJson = JsonSerializer.Serialize(new
                {
                    Message = "Inventory updated successfully.",
                    payload.MaterialNumber,
                    payload.NewQuantity
                });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                request.Status = ApprovalStatus.ExecutionFailed;
                request.FailureReason = ex.Message;
            }
            await _approvalStore.UpdateAsync(request, cancellationToken);
            return request;
        }
        finally
        {
            _decisionLock.Release();
        }
    }
}