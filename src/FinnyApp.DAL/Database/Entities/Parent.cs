using System.ComponentModel.DataAnnotations;

namespace FinnyApp.DAL.Database.Entities
{
    public class Parent
    {
        public int ID { get; set; }

        [Required]
        [MaxLength(100)]
        public required string Name { get; set; }

        [Required]
        [MaxLength(100)]
        public required string Email { get; set; }

        [Required]
        [MaxLength(500)]
        public required string Password { get; set; }
    }
}
