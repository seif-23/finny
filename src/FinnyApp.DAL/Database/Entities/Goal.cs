namespace FinnyApp.DAL.Database.Entities
{
    public class Goal
    {
        public int ID { get; set; }
        public int ParentID { get; set; }
        public int? ChildID { get; set; }
        public string Title { get; set; } = "Add Title";
        public int TaskAmountToFinish { get; set; }

        public required Parent Parent { get; set; }
        public Child? Child { get; set; }
    }
}
