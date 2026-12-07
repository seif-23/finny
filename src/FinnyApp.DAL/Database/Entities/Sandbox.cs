namespace FinnyApp.DAL.Database.Entities
{
    public class Asset
    {
        public int ID { get; set; }
        public required string Symbol { get; set; }
        public required string Name { get; set; }
        public decimal Price { get; set; }
        public decimal RiskLevel { get; set; }
    }

    public class Holding
    {
        public int ID { get; set; }
        public int ChildID { get; set; }
        public int AssetID { get; set; }
        public decimal Quantity { get; set; }
        public decimal AverageCost { get; set; }

        public required Child Child { get; set; }
        public required Asset Asset { get; set; }
    }
}
