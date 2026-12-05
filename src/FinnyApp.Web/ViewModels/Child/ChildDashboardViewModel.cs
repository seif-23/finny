using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ViewModels.Child;

public class ChildDashboardViewModel
{
    public FinnyApp.DAL.Database.Entities.Child Child { get; set; } = null!;
    public List<ChildTaskProgress> Tasks { get; set; } = new();
    public List<Jar> Jars { get; set; } = new();
    public int AssignedCount { get; set; }
    public int WaitingCount { get; set; }
    public int ApprovedCount { get; set; }
}
