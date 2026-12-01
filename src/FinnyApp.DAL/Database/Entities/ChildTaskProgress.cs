using Microsoft.EntityFrameworkCore;

namespace FinnyApp.DAL.Database.Entities
{
    public class ChildTaskProgress
    {
        public int ID { get; set; }
        public int TaskID { get; set; }
        public int ChildID { get; set; }
        public bool Status { get; set; }

        [DeleteBehavior(DeleteBehavior.Restrict)]
        public required Task Task { get; set; }
        public required Child Child { get; set; }
    }
}
