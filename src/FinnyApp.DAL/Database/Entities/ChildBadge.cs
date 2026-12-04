namespace FinnyApp.DAL.Database.Entities;

public class ChildBadge
{
    public int ID { get; set; }
    public int ChildID { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTime AwardedAt { get; set; } = DateTime.UtcNow;
    public required Child Child { get; set; }
}
