using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.ViewModels.Auth
{
    public class ChildLoginViewModel
    {
        [Required(ErrorMessage = "Parent email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string ParentEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "PIN is required.")]
        [StringLength(4, MinimumLength = 4, ErrorMessage = "PIN must be exactly 4 characters.")]
        [DataType(DataType.Password)]
        public string PIN { get; set; } = string.Empty;
    }
}
