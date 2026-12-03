using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.Models.ModelViews
{
    public class EditTaskViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Task ID must be positive.")]
        public int TaskId { get; set; }

        [Required(ErrorMessage = "Task title is required.")]
        [StringLength(200, ErrorMessage = "Title must be 200 characters or fewer.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Task description is required.")]
        [StringLength(1000, ErrorMessage = "Description must be 1000 characters or fewer.")]
        public string Detail { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Please select a child.")]
        public int ChildId { get; set; }

        [Range(0, 100000, ErrorMessage = "Reward must be 0 or more Finnies.")]
        public int RewardAmount { get; set; }
    }
}
