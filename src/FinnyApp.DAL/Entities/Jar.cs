namespace FinnyApp.DAL.Entities
{
    public class Jar
    {
        public int ID { get; set; }
        public int ChildID { get; set; }
        public JarType Type { get; set; }
        public int Balance { get; set; }
        public int Percentage { get; set; }

        public Child? Child { get; set; }
    }
}
