
using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.Models.ModelViews
{
    public class CreateGoalViewModel
    {
        [Required(ErrorMessage = "Goal title is required.")]
        [StringLength(200, ErrorMessage = "Title must be 200 characters or fewer.")]
        public string Title { get; set; } = string.Empty;

        [Range(1, 1000, ErrorMessage = "Tasks to finish must be at least 1.")]
        public int Amount { get; set; } = 1;

        [Required(ErrorMessage = "Please select a child.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid child.")]
        public int ChildId { get; set; }
    }
}
