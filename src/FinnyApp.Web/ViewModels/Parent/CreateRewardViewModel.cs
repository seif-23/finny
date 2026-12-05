using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.ViewModels.Parent;

public class CreateRewardViewModel
{
    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int FinniesCost { get; set; } = 1;
}
