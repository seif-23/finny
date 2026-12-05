using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.BLL.Interfaces;

public interface IJarService
{
    Task<List<Jar>> GetJarsAsync(int childId);
    Task<List<Jar>> GetChildJarsAsync(int childId);
    Task<bool> TransferAsync(int childId, JarType from, JarType to, int amount);
}
