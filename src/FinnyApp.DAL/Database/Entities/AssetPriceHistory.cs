namespace FinnyApp.DAL.Database.Entities;

public class AssetPriceHistory
{
    public int ID { get; set; }
    public int AssetID { get; set; }
    public decimal Price { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    public required Asset Asset { get; set; }
}
