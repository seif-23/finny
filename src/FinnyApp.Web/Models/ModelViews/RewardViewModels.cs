using System.ComponentModel.DataAnnotations;
using FinnyApp.DAL.Entities;

namespace FinnyApp.Web.Models.ModelViews
{
    public class CreateRewardViewModel
    {
        [Required(ErrorMessage = "Reward title is required.")]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Finnies cost is required.")]
        [Range(1, 100000, ErrorMessage = "Cost must be greater than 0.")]
        public int FinniesCost { get; set; }
    }

    public class EditRewardViewModel
    {
        public int RewardId { get; set; }

        [Required(ErrorMessage = "Reward title is required.")]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Finnies cost is required.")]
        [Range(1, 100000, ErrorMessage = "Cost must be greater than 0.")]
        public int FinniesCost { get; set; }
    }

    public class ParentRewardsPageViewModel
    {
        public List<Reward> Rewards { get; set; } = new();
    }

    public class ChildRewardShopViewModel
    {
        public int ChildId { get; set; }
        public string ChildName { get; set; } = string.Empty;
        public int CurrentBalance { get; set; }
        public List<Reward> AvailableRewards { get; set; } = new();
        public List<ChildRewardSelection> RedeemedHistory { get; set; } = new();
    }
}
