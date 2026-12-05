using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ViewModels.Parent;

public class ChildrenViewModel
{
    public CreateChildViewModel NewChild { get; set; } = new();
    public List<FinnyApp.DAL.Database.Entities.Child> Children { get; set; } = new();
}
