using FinnyApp.BLL.Models;
using FinnyApp.DAL.Entities;

namespace FinnyApp.BLL.Services.Interfaces
{
    public interface IJarService
    {
        Task<List<Jar>> GetJarsAsync(int childId);
        Task EnsureJarsAsync(int childId);
        Task DistributeAsync(int childId, int amount);
        Task<ServiceResult> UpdatePercentagesAsync(int childId, int save, int spend, int give, int invest);
        Task<ServiceResult> TransferAsync(int childId, JarType sourceType, JarType destinationType, int amount);
    }
}
