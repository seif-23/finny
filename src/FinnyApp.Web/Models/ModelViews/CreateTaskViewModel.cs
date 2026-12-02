using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.Models.ModelViews
{
    public class CreateTaskViewModel
    {
        [Required(ErrorMessage = "Task title is required.")]
        [StringLength(200, ErrorMessage = "Title must be 200 characters or fewer.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Task description is required.")]
        [StringLength(1000, ErrorMessage = "Description must be 1000 characters or fewer.")]
        public string Detail { get; set; } = string.Empty;

        [MinLength(1, ErrorMessage = "Please select at least one child.")]
        public List<int> ChildIds { get; set; } = new();

        [Range(0, 100000, ErrorMessage = "Reward must be 0 or more Finnies.")]
        public int RewardAmount { get; set; }
    }
}
