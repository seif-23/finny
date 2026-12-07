using FinnyApp.BLL.Models;
using FinnyApp.BLL.Services;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.DAL.Database.Repositories.Classes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FinnyApp.Tests;

public class GoalsJarsGamificationTests : IAsyncLifetime
{
    private readonly string _dbName = $"FinnyAppTest_{Guid.NewGuid():N}";
    private string ConnectionString => $"Server=(localdb)\\mssqllocaldb;Database={_dbName};Trusted_Connection=True;MultipleActiveResultSets=true";
    private DataContext _context = null!;
    private PasswordHasher<Child> _childHasher = null!;
    private AuthService _authService = null!;
    private ParentService _parentService = null!;
    private ChildService _childService = null!;
    private JarService _jarService = null!;
    private DashboardService _dashboardService = null!;

    public async Task InitializeAsync()
    {
        _context = NewContext();
        await _context.Database.MigrateAsync();
        _childHasher = new PasswordHasher<Child>();
        _authService = new AuthService(_context, new PasswordHasher<Parent>(), _childHasher);
        _parentService = new ParentService(_context, _childHasher);
        _childService = new ChildService(_context);
        _jarService = new JarService(_context);
        _dashboardService = new DashboardService(new DashboardRepository(_context), _jarService);
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    private DataContext NewContext() => new(new DbContextOptionsBuilder<DataContext>().UseSqlServer(ConnectionString).Options);

    private async Task<Parent> NewParentAsync(string email) =>
        (await _authService.RegisterParentAsync("Parent", email, "StrongPass123")).Data!;

    private async Task<Child> NewChildAsync(int parentId, string name, string pin) =>
        (await _parentService.CreateChildAsync(parentId, name, pin)).Data!;

    private async Task<int> SubmitTaskAsync(int parentId, int childId, int reward = 10)
    {
        var task = (await _parentService.CreateTaskAsync(parentId, "Task", "Do the task", childId, reward)).Data!;
        var progress = (await _childService.GetChildTasksAsync(childId)).Single(item => item.TaskID == task.ID);
        Assert.True((await _childService.MarkTaskDoneAsync(childId, progress.ID)).Succeeded);
        return progress.ID;
    }

    private async Task ApproveNewTaskAsync(int parentId, int childId, int reward = 10)
    {
        var progressId = await SubmitTaskAsync(parentId, childId, reward);
        Assert.True((await _parentService.ApproveTaskAsync(parentId, progressId)).Succeeded);
    }

    private async Task<Child> ReloadChildAsync(int childId)
    {
        await using var ctx = NewContext();
        return await ctx.ChildTable.AsNoTracking().FirstAsync(child => child.ID == childId);
    }

    // ---------- S2-2: goal progress family isolation ----------

    [Fact]
    public async Task ApproveTask_NeverUpdatesAnotherFamilysGoals()
    {
        var p1 = await NewParentAsync("iso1@example.com");
        var p2 = await NewParentAsync("iso2@example.com");
        var kid1 = await NewChildAsync(p1.ID, "Kid One", "1234");
        var kid1Sibling = await NewChildAsync(p1.ID, "Kid Sibling", "5678");
        var kid2 = await NewChildAsync(p2.ID, "Other Kid", "1234");

        var p1Family = (await _parentService.CreateGoalAsync(p1.ID, "P1 family", 3, null)).Data!;
        var p1Own = (await _parentService.CreateGoalAsync(p1.ID, "P1 kid goal", 3, kid1.ID)).Data!;
        var p1SiblingGoal = (await _parentService.CreateGoalAsync(p1.ID, "Sibling goal", 3, kid1Sibling.ID)).Data!;
        var p2Family = (await _parentService.CreateGoalAsync(p2.ID, "P2 family", 3, null)).Data!;
        var p2Own = (await _parentService.CreateGoalAsync(p2.ID, "P2 kid goal", 3, kid2.ID)).Data!;

        await ApproveNewTaskAsync(p1.ID, kid1.ID);

        var rows = await _context.ChildGoalProgressTable.AsNoTracking().ToListAsync();
        Assert.Equal(1, rows.Single(r => r.ChildID == kid1.ID && r.GoalID == p1Family.ID).TasksProgress);
        Assert.Equal(1, rows.Single(r => r.ChildID == kid1.ID && r.GoalID == p1Own.ID).TasksProgress);
        // Sibling-specific goal and sibling's family progress untouched
        Assert.Equal(0, rows.Single(r => r.ChildID == kid1Sibling.ID && r.GoalID == p1SiblingGoal.ID).TasksProgress);
        Assert.Equal(0, rows.Single(r => r.ChildID == kid1Sibling.ID && r.GoalID == p1Family.ID).TasksProgress);
        Assert.DoesNotContain(rows, r => r.ChildID == kid1.ID && r.GoalID == p1SiblingGoal.ID);
        // Other family: no rows created for kid1, existing rows unchanged
        Assert.DoesNotContain(rows, r => r.ChildID == kid1.ID && (r.GoalID == p2Family.ID || r.GoalID == p2Own.ID));
        Assert.All(rows.Where(r => r.GoalID == p2Family.ID || r.GoalID == p2Own.ID), r => Assert.Equal(0, r.TasksProgress));
        Assert.Equal(2, (await _childService.GetChildGoalsAsync(kid1.ID)).Count);
    }

    [Fact]
    public async Task ApproveTask_FamilyGoalCreatedBeforeChildExisted_CountsOnlyOncePerApproval()
    {
        var parent = await NewParentAsync("late@example.com");
        var familyGoal = (await _parentService.CreateGoalAsync(parent.ID, "Family", 2, null)).Data!;
        var lateKid = await NewChildAsync(parent.ID, "Late Kid", "1234");

        var progressId = await SubmitTaskAsync(parent.ID, lateKid.ID);
        Assert.True((await _parentService.ApproveTaskAsync(parent.ID, progressId)).Succeeded);
        Assert.False((await _parentService.ApproveTaskAsync(parent.ID, progressId)).Succeeded);

        var row = await _context.ChildGoalProgressTable.AsNoTracking().SingleAsync(r => r.ChildID == lateKid.ID && r.GoalID == familyGoal.ID);
        Assert.Equal(1, row.TasksProgress);
    }

    // ---------- S2-1: goal edit / delete ----------

    [Fact]
    public async Task UpdateAndDeleteGoal_RequireOwnership_AndKeepProgressForCoveredChildren()
    {
        var p1 = await NewParentAsync("edit1@example.com");
        var p2 = await NewParentAsync("edit2@example.com");
        var kidA = await NewChildAsync(p1.ID, "A", "1111");
        var kidB = await NewChildAsync(p1.ID, "B", "2222");
        var stranger = await NewChildAsync(p2.ID, "Stranger", "1111");
        var goal = (await _parentService.CreateGoalAsync(p1.ID, "Family", 5, null)).Data!;
        await ApproveNewTaskAsync(p1.ID, kidA.ID);

        // Another parent cannot edit or delete
        Assert.False((await _parentService.UpdateGoalAsync(p2.ID, goal.ID, "Hacked", 1, null)).Succeeded);
        Assert.False((await _parentService.DeleteGoalAsync(p2.ID, goal.ID)).Succeeded);
        // Cannot assign to another family's child, and validation applies
        Assert.False((await _parentService.UpdateGoalAsync(p1.ID, goal.ID, "Family", 5, stranger.ID)).Succeeded);
        Assert.False((await _parentService.UpdateGoalAsync(p1.ID, goal.ID, "   ", 5, null)).Succeeded);
        Assert.False((await _parentService.UpdateGoalAsync(p1.ID, goal.ID, "Family", 0, null)).Succeeded);

        // Title/target change keeps progress
        Assert.True((await _parentService.UpdateGoalAsync(p1.ID, goal.ID, "Renamed", 3, null)).Succeeded);
        var stored = await _context.GoalTable.AsNoTracking().SingleAsync(g => g.ID == goal.ID);
        Assert.Equal("Renamed", stored.Title);
        Assert.Equal(3, stored.TaskAmountToFinish);
        Assert.Equal(1, (await _childService.GetChildGoalsAsync(kidA.ID)).Single().TasksProgress);

        // Family -> kidA only: kidA keeps progress, kidB row removed
        Assert.True((await _parentService.UpdateGoalAsync(p1.ID, goal.ID, "Renamed", 3, kidA.ID)).Succeeded);
        Assert.Equal(1, (await _childService.GetChildGoalsAsync(kidA.ID)).Single().TasksProgress);
        Assert.Empty(await _childService.GetChildGoalsAsync(kidB.ID));

        // Back to family-wide: kidB starts at zero
        Assert.True((await _parentService.UpdateGoalAsync(p1.ID, goal.ID, "Renamed", 3, null)).Succeeded);
        Assert.Equal(0, (await _childService.GetChildGoalsAsync(kidB.ID)).Single().TasksProgress);

        // Owner deletes: goal and progress rows are gone
        Assert.True((await _parentService.DeleteGoalAsync(p1.ID, goal.ID)).Succeeded);
        Assert.False(await _context.GoalTable.AnyAsync(g => g.ID == goal.ID));
        Assert.False(await _context.ChildGoalProgressTable.AnyAsync(r => r.GoalID == goal.ID));
    }

    // ---------- S3-4: jar percentage settings ----------

    [Fact]
    public async Task UpdateJarPercentages_ValidatesTotalAndOwnership_DoesNotChangeBalances_AndAppliesToFutureRewards()
    {
        var p1 = await NewParentAsync("jars1@example.com");
        var p2 = await NewParentAsync("jars2@example.com");
        var kid = await NewChildAsync(p1.ID, "Kid", "1234");
        await ApproveNewTaskAsync(p1.ID, kid.ID, 100); // 40/30/10/20 split
        var before = (await _jarService.GetChildJarsAsync(kid.ID)).ToDictionary(j => j.Type, j => j.Balance);

        Assert.False((await _jarService.UpdatePercentagesAsync(p1.ID, kid.ID, 50, 30, 10, 20)).Succeeded); // 110
        Assert.False((await _jarService.UpdatePercentagesAsync(p1.ID, kid.ID, 40, 30, 10, 10)).Succeeded); // 90
        Assert.False((await _jarService.UpdatePercentagesAsync(p1.ID, kid.ID, -10, 60, 30, 20)).Succeeded); // negative
        Assert.False((await _jarService.UpdatePercentagesAsync(p1.ID, kid.ID, 101, 0, 0, -1)).Succeeded);
        Assert.False((await _jarService.UpdatePercentagesAsync(p2.ID, kid.ID, 25, 25, 25, 25)).Succeeded); // not owner
        Assert.Equal(new[] { 40, 30, 10, 20 }, (await _jarService.GetChildJarsAsync(kid.ID)).Select(j => j.Percentage));

        Assert.True((await _jarService.UpdatePercentagesAsync(p1.ID, kid.ID, 25, 25, 25, 25)).Succeeded);
        var after = await _jarService.GetChildJarsAsync(kid.ID);
        Assert.Equal(new[] { 25, 25, 25, 25 }, after.Select(j => j.Percentage));
        Assert.All(after, jar => Assert.Equal(before[jar.Type], jar.Balance));

        await ApproveNewTaskAsync(p1.ID, kid.ID, 100);
        await using var ctx = NewContext();
        var final = await ctx.JarTable.AsNoTracking().Where(j => j.ChildID == kid.ID).ToListAsync();
        Assert.All(final, jar => Assert.Equal(before[jar.Type] + 25, jar.Balance));

        Assert.True((await _jarService.UpdatePercentagesAsync(p1.ID, kid.ID, 100, 0, 0, 0)).Succeeded);
    }

    // ---------- S4-2: gamification ----------

    [Fact]
    public async Task Approvals_AwardXpOnce_LevelUp_AndAwardEachBadgeOnce()
    {
        var parent = await NewParentAsync("xp@example.com");
        var kid = await NewChildAsync(parent.ID, "Kid", "1234");

        var progressId = await SubmitTaskAsync(parent.ID, kid.ID);
        Assert.True((await _parentService.ApproveTaskAsync(parent.ID, progressId)).Succeeded);
        Assert.False((await _parentService.ApproveTaskAsync(parent.ID, progressId)).Succeeded);

        var afterOne = await ReloadChildAsync(kid.ID);
        Assert.Equal(GamificationRules.XpPerApprovedTask, afterOne.ExperiencePoints);
        Assert.Equal(1, afterOne.Level);
        Assert.Equal(1, afterOne.CurrentStreak);
        Assert.NotNull(afterOne.LastApprovedAt);
        Assert.Equal(new[] { "first-steps" }, (await _childService.GetChildBadgesAsync(kid.ID)).Select(b => b.Code));

        for (var i = 0; i < 9; i++) await ApproveNewTaskAsync(parent.ID, kid.ID);

        var afterTen = await ReloadChildAsync(kid.ID);
        Assert.Equal(100, afterTen.ExperiencePoints);
        Assert.Equal(2, afterTen.Level);
        Assert.Equal(1, afterTen.CurrentStreak); // all on the same day
        var codes = (await _childService.GetChildBadgesAsync(kid.ID)).Select(b => b.Code).ToList();
        Assert.Equal(new[] { "first-steps", "getting-started", "hard-worker" }.OrderBy(c => c), codes.OrderBy(c => c));
        Assert.Equal(codes.Count, codes.Distinct().Count());

        // Rejection gives nothing
        var rejectedId = await SubmitTaskAsync(parent.ID, kid.ID);
        Assert.True((await _parentService.RejectTaskAsync(parent.ID, rejectedId)).Succeeded);
        Assert.Equal(100, (await ReloadChildAsync(kid.ID)).ExperiencePoints);
    }

    [Fact]
    public async Task Streak_ExtendsOnConsecutiveDays_ResetsAfterGap_AndAwardsWeeklyBadge()
    {
        var parent = await NewParentAsync("streak@example.com");
        var kid = await NewChildAsync(parent.ID, "Kid", "1234");

        // Simulate: last approval yesterday with a 6-day streak
        await _context.ChildTable.Where(c => c.ID == kid.ID).ExecuteUpdateAsync(u => u
            .SetProperty(c => c.CurrentStreak, 6)
            .SetProperty(c => c.LastApprovedAt, DateTime.UtcNow.AddDays(-1)));
        await ApproveNewTaskAsync(parent.ID, kid.ID);
        var afterSeven = await ReloadChildAsync(kid.ID);
        Assert.Equal(7, afterSeven.CurrentStreak);
        Assert.Contains("weekly-streak", (await _childService.GetChildBadgesAsync(kid.ID)).Select(b => b.Code));

        // Same day keeps the streak
        await ApproveNewTaskAsync(parent.ID, kid.ID);
        Assert.Equal(7, (await ReloadChildAsync(kid.ID)).CurrentStreak);

        // A gap resets it; badge is not awarded twice
        await _context.ChildTable.Where(c => c.ID == kid.ID).ExecuteUpdateAsync(u => u
            .SetProperty(c => c.LastApprovedAt, DateTime.UtcNow.AddDays(-3)));
        await ApproveNewTaskAsync(parent.ID, kid.ID);
        Assert.Equal(1, (await ReloadChildAsync(kid.ID)).CurrentStreak);
        Assert.Single((await _childService.GetChildBadgesAsync(kid.ID)).Where(b => b.Code == "weekly-streak"));

        // Displayed streak is 0 once it has lapsed
        var lapsed = new Child { Name = "x", PIN = "x", Parent = parent, CurrentStreak = 5, LastApprovedAt = DateTime.UtcNow.AddDays(-2) };
        Assert.Equal(0, GamificationRules.GetActiveStreak(lapsed, DateTime.UtcNow));
    }

    [Fact]
    public async Task ConcurrentApprovals_OfDifferentTasks_ForSameChild_DoNotLoseXp()
    {
        var parent = await NewParentAsync("concxp@example.com");
        var kid = await NewChildAsync(parent.ID, "Kid", "1234");
        var first = await SubmitTaskAsync(parent.ID, kid.ID);
        var second = await SubmitTaskAsync(parent.ID, kid.ID);

        using var barrier = new Barrier(2);
        async Task<ServiceResult<bool>> Approve(int progressId)
        {
            await using var ctx = NewContext();
            var service = new ParentService(ctx, _childHasher);
            barrier.SignalAndWait();
            return await service.ApproveTaskAsync(parent.ID, progressId);
        }
        var results = await Task.WhenAll(Task.Run(() => Approve(first)), Task.Run(() => Approve(second)));

        Assert.All(results, r => Assert.True(r.Succeeded, r.Error));
        var child = await ReloadChildAsync(kid.ID);
        Assert.Equal(2 * GamificationRules.XpPerApprovedTask, child.ExperiencePoints);
        Assert.Equal(20, child.Finnies);
        await using var ctx = NewContext();
        Assert.Single(await ctx.ChildBadgeTable.Where(b => b.ChildID == kid.ID && b.Code == "first-steps").ToListAsync());
    }

    [Fact]
    public async Task ConcurrentApprovals_InDifferentFamilies_BothSucceed()
    {
        var p1 = await NewParentAsync("concfam1@example.com");
        var p2 = await NewParentAsync("concfam2@example.com");
        var kid1 = await NewChildAsync(p1.ID, "Kid1", "1234");
        var kid2 = await NewChildAsync(p2.ID, "Kid2", "1234");
        await _parentService.CreateGoalAsync(p1.ID, "Family 1", 3, null);
        await _parentService.CreateGoalAsync(p2.ID, "Family 2", 3, null);
        var first = await SubmitTaskAsync(p1.ID, kid1.ID);
        var second = await SubmitTaskAsync(p2.ID, kid2.ID);

        for (var round = 0; round < 3; round++)
        {
            using var barrier = new Barrier(2);
            async Task<ServiceResult<bool>> Approve(int parentId, int progressId)
            {
                await using var ctx = NewContext();
                var service = new ParentService(ctx, _childHasher);
                barrier.SignalAndWait();
                return await service.ApproveTaskAsync(parentId, progressId);
            }
            var results = await Task.WhenAll(Task.Run(() => Approve(p1.ID, first)), Task.Run(() => Approve(p2.ID, second)));
            Assert.All(results, r => Assert.True(r.Succeeded, r.Error));
            if (round < 2)
            {
                first = await SubmitTaskAsync(p1.ID, kid1.ID);
                second = await SubmitTaskAsync(p2.ID, kid2.ID);
            }
        }

        Assert.Equal(30, (await ReloadChildAsync(kid1.ID)).ExperiencePoints);
        Assert.Equal(30, (await ReloadChildAsync(kid2.ID)).ExperiencePoints);
        await using var verify = NewContext();
        var rows = await verify.ChildGoalProgressTable.AsNoTracking().Include(r => r.Goal).ToListAsync();
        Assert.All(rows, r => Assert.Equal(3, r.TasksProgress));
        Assert.All(rows, r => Assert.Equal(r.ChildID == kid1.ID ? p1.ID : p2.ID, r.Goal.ParentID));
    }

    // ---------- S4-6: parent dashboard data ----------

    [Fact]
    public async Task ParentDashboard_ShowsOnlyOwnFamily_WithGoalsDailyActivityAndInvestments()
    {
        var p1 = await NewParentAsync("dash1@example.com");
        var p2 = await NewParentAsync("dash2@example.com");
        var kid = await NewChildAsync(p1.ID, "Kid", "1234");
        var other = await NewChildAsync(p2.ID, "Other", "1234");
        await _parentService.CreateGoalAsync(p1.ID, "Mine", 4, null);
        await _parentService.CreateGoalAsync(p2.ID, "Theirs", 4, null);
        await ApproveNewTaskAsync(p1.ID, kid.ID, 100);
        await ApproveNewTaskAsync(p2.ID, other.ID, 70);

        var sandbox = new SandboxService(_context);
        var asset = (await sandbox.GetAssetsAsync()).First();
        Assert.True((await sandbox.BuyAsync(kid.ID, asset.ID, 1m)).Succeeded);

        var stats = Assert.Single(await _dashboardService.GetParentDashboardAsync(p1.ID));
        Assert.Equal(kid.ID, stats.Child.ID);
        Assert.Equal(100, stats.FinniesEarnedThisWeek);
        Assert.Equal(7, stats.DailyActivity.Count);
        Assert.Equal(1, stats.DailyActivity.Sum(d => d.TasksApproved));
        Assert.Equal(1, stats.DailyActivity.Last().TasksApproved);
        Assert.Equal(100, stats.DailyActivity.Sum(d => d.FinniesEarned));
        var goal = Assert.Single(stats.Goals);
        Assert.Equal("Mine", goal.Goal.Title);
        Assert.Equal(1, goal.TasksProgress);
        Assert.Single(stats.Holdings);
        Assert.Equal(asset.Price, stats.HoldingsValue);
        Assert.Equal(stats.Jars.Single(j => j.Type == JarType.Invest).Balance, stats.InvestJarBalance);
    }
}
