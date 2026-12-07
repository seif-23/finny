using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ViewModels.Child;

public class ChildDashboardViewModel
{
    public FinnyApp.DAL.Database.Entities.Child Child { get; set; } = null!;
    public List<ChildTaskProgress> Tasks { get; set; } = new();
    public List<Jar> Jars { get; set; } = new();
    public int AssignedCount { get; set; }
    public int WaitingCount { get; set; }
    public int ApprovedCount { get; set; }

    // Gamification (values come from the database and GamificationRules).
    public int Level { get; set; }
    public int ExperiencePoints { get; set; }
    public int XpIntoLevel { get; set; }
    public int XpPerLevel { get; set; }
    public int LevelPercent => XpPerLevel <= 0 ? 0 : Math.Clamp(XpIntoLevel * 100 / XpPerLevel, 0, 100);
    public int XpToNextLevel => Math.Max(0, XpPerLevel - XpIntoLevel);
    public int Streak { get; set; }
    public List<BadgeViewModel> Badges { get; set; } = new();

    public int TotalJarBalance => Jars.Sum(jar => Math.Max(0, jar.Balance));

    // Share of the child's jar Finnies held in this jar, between 0 and 100.
    public int GetJarFillPercent(Jar jar)
    {
        return TotalJarBalance == 0 ? 0 : Math.Clamp(Math.Max(0, jar.Balance) * 100 / TotalJarBalance, 0, 100);
    }
}

public class BadgeViewModel
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool Earned { get; set; }
    public DateTime? AwardedAt { get; set; }
}
