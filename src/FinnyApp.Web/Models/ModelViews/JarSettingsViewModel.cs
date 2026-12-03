using FinnyApp.DAL.Entities;

namespace FinnyApp.Web.Models.ModelViews;

public class JarSettingsViewModel
{
    public required IReadOnlyList<Child> Children { get; set; }
    public int ChildId { get; set; }
    public IReadOnlyList<Jar> Jars { get; set; } = [];
    public int SavePercentage { get; set; }
    public int SpendPercentage { get; set; }
    public int GivePercentage { get; set; }
    public int InvestPercentage { get; set; }
}
