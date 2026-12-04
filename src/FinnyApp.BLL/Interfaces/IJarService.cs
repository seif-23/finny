using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.BLL.Interfaces
{
    public interface IJarService
    {
        Task<List<Jar>> GetChildJarsAsync(int childId);
    }
}
