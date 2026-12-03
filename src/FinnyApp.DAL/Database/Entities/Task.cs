namespace FinnyApp.DAL.Database.Entities
{
    public class Task
    {
        public int ID { get; set; }
        public string Title { get; set; } = "Add Title";
        public string Description { get; set; } = "Add Description";
        public int FinAmount { get; set; }

        public int ParentID { get; set; }
        public required Parent Parent { get; set; }
    }
}
