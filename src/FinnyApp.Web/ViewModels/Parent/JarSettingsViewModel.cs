using System.ComponentModel.DataAnnotations;
using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ViewModels.Parent;

public class JarSettingsViewModel
{
    public List<ChildJarSettingsViewModel> Children { get; set; } = new();
}

public class ChildJarSettingsViewModel
{
    public FinnyApp.DAL.Database.Entities.Child Child { get; set; } = null!;
    public List<Jar> Jars { get; set; } = new();
}

public class UpdateJarPercentagesViewModel
{
    [Range(1, int.MaxValue)]
    public int ChildId { get; set; }

    [Range(0, 100, ErrorMessage = "Save must be between 0 and 100.")]
    public int Save { get; set; }

    [Range(0, 100, ErrorMessage = "Spend must be between 0 and 100.")]
    public int Spend { get; set; }

    [Range(0, 100, ErrorMessage = "Give must be between 0 and 100.")]
    public int Give { get; set; }

    [Range(0, 100, ErrorMessage = "Invest must be between 0 and 100.")]
    public int Invest { get; set; }
}
