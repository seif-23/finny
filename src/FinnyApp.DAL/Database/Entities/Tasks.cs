using System.ComponentModel.DataAnnotations;

namespace FinnyApp.DAL.Database.Entities
{
    public class Tasks
    {
        public int ID { get; set; }
        public int ParentID { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Range(0, int.MaxValue)]
        public int RewardAmount { get; set; }

        public required Parent Parent { get; set; }
    }
}
