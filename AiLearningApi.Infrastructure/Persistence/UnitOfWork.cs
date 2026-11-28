using AiLearningApi.Application.Abstraction;
using AiLearningApi.Application.Abstraction.Repositories;
using AiLearningApi.Infrastructure.Persistence.Repositories;

namespace AiLearningApi.Infrastructure.Persistence
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }
        private IChatRepository? _chatRepository;
        public IChatRepository ChatRepository
        {
            get
            {
                if(_chatRepository == null)
                {
                    _chatRepository = new ChatRepository();
                }
                return _chatRepository;
            }
        }

    }
}
