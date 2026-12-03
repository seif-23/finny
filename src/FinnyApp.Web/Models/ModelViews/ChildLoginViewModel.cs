using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.Models.ModelViews
{
    public class ChildLoginViewModel
    {
        [Required(ErrorMessage = "Parent email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string ParentEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "PIN is required.")]
        [RegularExpression(@"^\d{4}$", ErrorMessage = "PIN must be exactly 4 digits.")]
        [DataType(DataType.Password)]
        public string PIN { get; set; } = string.Empty;
    }
}
