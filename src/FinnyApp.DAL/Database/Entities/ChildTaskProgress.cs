using Microsoft.EntityFrameworkCore;

namespace FinnyApp.DAL.Database.Entities
{
    public class ChildTaskProgress
    {
        public int ID { get; set; }
        public int TaskID { get; set; }
        public int ChildID { get; set; }
        public TaskProgressStatus Status { get; set; } = TaskProgressStatus.Assigned;
        public DateTime? CompletedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }

        [DeleteBehavior(DeleteBehavior.Restrict)]
        public required Tasks Task { get; set; }
        public required Child Child { get; set; }
    }
}
