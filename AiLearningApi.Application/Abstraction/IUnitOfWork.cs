using AiLearningApi.Application.Abstraction.Repositories;

namespace AiLearningApi.Application.Abstraction
{
    public interface IUnitOfWork
    {
        public IChatRepository ChatRepository { get; }
    }
}
