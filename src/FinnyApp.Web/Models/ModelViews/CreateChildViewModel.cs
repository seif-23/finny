using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.Models.ModelViews
{
    public class CreateChildViewModel
    {
        [Required(ErrorMessage = "Child's name is required.")]
        [StringLength(100, MinimumLength = 1, ErrorMessage = "Name must be 100 characters or fewer.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "4-digit PIN is required.")]
        [RegularExpression(@"^\d{4}$", ErrorMessage = "PIN must be exactly 4 digits.")]
        [DataType(DataType.Password)]
        public string PIN { get; set; } = string.Empty;
    }
}
