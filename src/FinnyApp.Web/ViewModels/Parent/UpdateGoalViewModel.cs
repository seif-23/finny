using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.ViewModels.Parent;

public class UpdateGoalViewModel
{
    [Range(1, int.MaxValue)]
    public int GoalId { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int TasksToFinish { get; set; } = 1;

    public int? ChildId { get; set; }
}
