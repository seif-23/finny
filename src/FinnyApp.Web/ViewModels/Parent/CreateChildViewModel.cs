using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.ViewModels.Parent;

public class CreateChildViewModel
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required, RegularExpression("^[0-9]{4}$", ErrorMessage = "PIN must be exactly four digits.")]
    public string PIN { get; set; } = string.Empty;
}
