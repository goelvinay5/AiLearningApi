using System.Runtime.CompilerServices;

namespace AiLearningApi.Application.Abstraction.Services
{
    public interface IChatService
    {
        Task<Domain.Entities.ChatResponse> GetResponseAsync(string message, CancellationToken cancellationToken);
        IAsyncEnumerable<string> StreamResponseAsync(string message, [EnumeratorCancellation] CancellationToken cancellationToken = default);
    }
}
