using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.BLL.Models;

public enum BadgeRuleType
{
    ApprovedTasks = 0,
    Streak = 1
}

public class BadgeDefinition
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public BadgeRuleType RuleType { get; init; }
    public int Threshold { get; init; }
}

/// <summary>
/// Single place for all gamification rules (XP, levels, streaks and badges).
/// Badges are stored in ChildBadge by Code; names and descriptions come from here.
/// </summary>
public static class GamificationRules
{
    public const int XpPerApprovedTask = 10;
    public const int XpPerLevel = 100;

    public static readonly IReadOnlyList<BadgeDefinition> Badges = new List<BadgeDefinition>
    {
        new() { Code = "first-steps", Name = "First Steps", Description = "Get your first task approved.", RuleType = BadgeRuleType.ApprovedTasks, Threshold = 1 },
        new() { Code = "getting-started", Name = "Getting Started", Description = "Get 5 tasks approved.", RuleType = BadgeRuleType.ApprovedTasks, Threshold = 5 },
        new() { Code = "hard-worker", Name = "Hard Worker", Description = "Get 10 tasks approved.", RuleType = BadgeRuleType.ApprovedTasks, Threshold = 10 },
        new() { Code = "super-achiever", Name = "Super Achiever", Description = "Get 25 tasks approved.", RuleType = BadgeRuleType.ApprovedTasks, Threshold = 25 },
        new() { Code = "weekly-streak", Name = "Weekly Streak", Description = "Have tasks approved 7 days in a row.", RuleType = BadgeRuleType.Streak, Threshold = 7 }
    };

    public static BadgeDefinition? FindBadge(string code)
    {
        return Badges.FirstOrDefault(badge => badge.Code == code);
    }

    public static int GetLevel(int experiencePoints)
    {
        return Math.Max(0, experiencePoints) / XpPerLevel + 1;
    }

    public static int GetXpIntoCurrentLevel(int experiencePoints)
    {
        return Math.Max(0, experiencePoints) % XpPerLevel;
    }

    /// <summary>
    /// Streak after an approval at <paramref name="approvedAtUtc"/>. Days are counted in UTC.
    /// Same day keeps the streak, the next day extends it, a gap restarts it at 1.
    /// </summary>
    public static int GetStreakAfterApproval(int currentStreak, DateTime? lastApprovedAtUtc, DateTime approvedAtUtc)
    {
        if (lastApprovedAtUtc == null) return 1;
        var lastDay = lastApprovedAtUtc.Value.Date;
        var today = approvedAtUtc.Date;
        if (lastDay == today) return Math.Max(1, currentStreak);
        if (lastDay == today.AddDays(-1)) return Math.Max(1, currentStreak) + 1;
        return 1;
    }

    /// <summary>
    /// Streak to display now: it is broken when there was no approval today or yesterday (UTC).
    /// </summary>
    public static int GetActiveStreak(Child child, DateTime nowUtc)
    {
        if (child.LastApprovedAt == null) return 0;
        return child.LastApprovedAt.Value.Date >= nowUtc.Date.AddDays(-1) ? child.CurrentStreak : 0;
    }

    public static IEnumerable<BadgeDefinition> GetEarnedBadges(int approvedTaskCount, int streak)
    {
        return Badges.Where(badge => badge.RuleType == BadgeRuleType.ApprovedTasks
            ? approvedTaskCount >= badge.Threshold
            : streak >= badge.Threshold);
    }
}
