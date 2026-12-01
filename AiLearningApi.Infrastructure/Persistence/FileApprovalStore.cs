
using System.Text.Json;
using AiLearningApi.Application.Abstraction;
using AiLearningApi.Domain.Entities;

namespace AiLearningApi.Infrastructure.Persistence;

public class FileApprovalStore : IApprovalStore
{
    private readonly string _storagePath;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public FileApprovalStore(string storagePath)
    {
        _storagePath = storagePath;
        Directory.CreateDirectory(_storagePath);
    }

    public async Task CreateAsync(ApprovalRequest request, CancellationToken cancellationToken)
    {
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            string filePath = GetFilePath(request.Id);
            string json = JsonSerializer.Serialize(request, JsonOptions);
            string tempFilePath = filePath + "." + Guid.NewGuid() + ".tmp";
            try
            {
                await File.WriteAllTextAsync(tempFilePath, json, cancellationToken);
                File.Move(tempFilePath, filePath);
            }
            finally
            {
                if (File.Exists(tempFilePath)) File.Delete(tempFilePath);
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<ApprovalRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        string filePath = GetFilePath(id);
        if (!File.Exists(filePath)) return null;
        string json = await File.ReadAllTextAsync(filePath, cancellationToken);
        return JsonSerializer.Deserialize<ApprovalRequest>(json, JsonOptions);
    }

    public async Task<IReadOnlyList<ApprovalRequest>> GetAllAsync(CancellationToken cancellationToken)
    {
        var approvalRequests = new List<ApprovalRequest>();
        var files = Directory.GetFiles(_storagePath, "*.json");
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var json = await File.ReadAllTextAsync(file, cancellationToken);
            var request = JsonSerializer.Deserialize<ApprovalRequest>(json, JsonOptions);
            if (request is not null)
            {
                approvalRequests.Add(request);
            }
        }
        return approvalRequests;
    }

    public async Task UpdateAsync(ApprovalRequest request, CancellationToken cancellationToken)
    {
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            string filePath = GetFilePath(request.Id);
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"Approval request {request.Id} was not found.");
            }
            string json = JsonSerializer.Serialize(request, JsonOptions);
            string tempFilePath = filePath + "." + Guid.NewGuid() + ".tmp";
            try
            {
                await File.WriteAllTextAsync(tempFilePath, json, cancellationToken);
                File.Move(tempFilePath, filePath, overwrite: true);
            }
            finally
            {
                if (File.Exists(tempFilePath)) File.Delete(tempFilePath);
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private string GetFilePath(Guid id)
    {
        return Path.Combine(_storagePath, $"{id}.json");
    }
}
