namespace FinnyApp.DAL.Database.Entities
{
    public enum JarType
    {
        Save = 0,
        Spend = 1,
        Give = 2,
        Invest = 3
    }

    public class Jar
    {
        public int ID { get; set; }
        public int ChildID { get; set; }
        public JarType Type { get; set; }
        public int Balance { get; set; }
        public int Percentage { get; set; }

        public required Child Child { get; set; }
    }
}
