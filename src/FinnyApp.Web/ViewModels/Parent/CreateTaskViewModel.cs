using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.ViewModels.Parent;

public class CreateTaskViewModel
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required, MinLength(1, ErrorMessage = "Select at least one child.")]
    public List<int> ChildIds { get; set; } = new();

    [Range(0, int.MaxValue)]
    public int RewardAmount { get; set; } = 10;
}
