using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ViewModels.Parent;

public class TaskingViewModel
{
    public List<FinnyApp.DAL.Database.Entities.Child> Children { get; set; } = new();
    public List<ChildTaskProgress> Tasks { get; set; } = new();
    public CreateTaskViewModel NewTask { get; set; } = new();
}
