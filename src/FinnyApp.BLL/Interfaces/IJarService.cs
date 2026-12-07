using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.BLL.Interfaces;

public interface IJarService
{
    Task<List<Jar>> GetJarsAsync(int childId);
    Task<List<Jar>> GetChildJarsAsync(int childId);
    Task<ServiceResult<bool>> UpdatePercentagesAsync(int parentId, int childId, int save, int spend, int give, int invest);
    Task<bool> TransferAsync(int childId, JarType from, JarType to, int amount);
}
