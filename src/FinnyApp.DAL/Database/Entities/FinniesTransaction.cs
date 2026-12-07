using System.ComponentModel.DataAnnotations;

namespace FinnyApp.DAL.Database.Entities
{
    public class FinniesTransaction
    {
        public int ID { get; set; }
        public int ChildID { get; set; }
        public int? TaskID { get; set; }
        public int Amount { get; set; }

        [Required]
        [MaxLength(300)]
        public required string Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public required Child Child { get; set; }
        public Tasks? Task { get; set; }
    }
}
