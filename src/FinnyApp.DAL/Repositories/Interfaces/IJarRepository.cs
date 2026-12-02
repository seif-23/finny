using FinnyApp.DAL.Entities;

namespace FinnyApp.DAL.Repositories.Interfaces
{
    public interface IJarRepository
    {
        Task<bool> ChildExistsAsync(int childId);
        Task<List<Jar>> GetByChildIdAsync(int childId);
        void Add(Jar jar);
        Task SaveAsync();
    }
}
