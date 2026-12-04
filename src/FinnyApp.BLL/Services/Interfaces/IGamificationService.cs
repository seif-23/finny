using FinnyApp.DAL.Entities;

namespace FinnyApp.BLL.Services.Interfaces;

public interface IGamificationService
{
    Task AwardApprovedTaskAsync(int childId, DateTime approvedAt);
    Task<List<ChildBadge>> GetBadgesAsync(int childId);
}
