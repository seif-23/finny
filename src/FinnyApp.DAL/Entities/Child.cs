using System.ComponentModel.DataAnnotations;

namespace FinnyApp.DAL.Entities
{
    public class Child
    {
        public int ID { get; set; }
        public int ParentID { get; set; }

        [Required]
        [MaxLength(100)]
        public required string Name { get; set; }

        [Required]
        [MaxLength(500)]
        public required string PIN { get; set; }

        public int Finnies { get; set; }
        public int ExperiencePoints { get; set; }
        public int Level { get; set; } = 1;
        public int CurrentStreak { get; set; }
        public DateTime? LastApprovedAt { get; set; }

        public required Parent Parent { get; set; }

        public List<Jar> Jars { get; set; } = new List<Jar>();
    }
}
