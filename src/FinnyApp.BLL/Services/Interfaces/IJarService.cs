using FinnyApp.DAL.Entities;

namespace FinnyApp.BLL.Services.Interfaces
{
    public interface IJarService
    {
        Task<List<Jar>> GetChildJarsAsync(int childId);
    }
}
