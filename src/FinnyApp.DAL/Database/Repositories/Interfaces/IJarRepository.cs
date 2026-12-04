using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.DAL.Database.Repositories.Interfaces
{
    public interface IJarRepository
    {
        Task<bool> ChildExistsAsync(int childId);
        Task<List<Jar>> GetByChildIdAsync(int childId);
        void Add(Jar jar);
        Task SaveAsync();
    }
}
