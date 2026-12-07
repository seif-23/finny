using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.ViewModels.Parent;

public class UpdateTaskViewModel
{
    [Range(1, int.MaxValue)]
    public int TaskId { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int ChildId { get; set; }

    [Range(0, int.MaxValue)]
    public int RewardAmount { get; set; }
}
