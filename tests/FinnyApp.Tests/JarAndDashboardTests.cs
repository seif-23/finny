using FinnyApp.BLL.Services;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FinnyApp.Tests;

public class JarAndDashboardTests : IAsyncLifetime
{
    private readonly string _dbName = $"FinnyAppTest_{Guid.NewGuid():N}";
    private DContext _context = null!;
    private AuthService _authService = null!;
    private ParentService _parentService = null!;
    private ChildService _childService = null!;
    private JarService _jarService = null!;
    private ParentDashboardService _dashboardService = null!;

    // Runs before every test: creates a new empty database.
    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<DContext>()
            .UseSqlServer($"Server=(localdb)\\mssqllocaldb;Database={_dbName};Trusted_Connection=True;MultipleActiveResultSets=true")
            .Options;

        _context = new DContext(options);
        await _context.Database.MigrateAsync();

        var childHasher = new PasswordHasher<Child>();
        _authService = new AuthService(_context, new PasswordHasher<Parent>(), childHasher);
        _jarService = new JarService(_context);
        _parentService = new ParentService(_context, childHasher, _jarService, new GamificationService(_context));
        _childService = new ChildService(_context);
        _dashboardService = new ParentDashboardService(_context, _jarService);
    }

    // Runs after every test: deletes that database.
    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    private async Task<(Parent parent, Child child)> CreateFamilyAsync()
    {
        var parent = (await _authService.RegisterParentAsync("Parent", "jar@example.com", "StrongPass123")).Data!;
        var child = (await _parentService.CreateChildAsync(parent.ID, "Kid", "1234")).Data!;
        return (parent, child);
    }

    [Fact]
    public async Task NewChild_GetsFourJars_WithDefaultPercentages()
    {
        var (_, child) = await CreateFamilyAsync();

        var jars = await _jarService.GetJarsAsync(child.ID);

        Assert.Equal(4, jars.Count);
        Assert.Equal(new[] { 40, 30, 10, 20 }, jars.Select(j => j.Percentage));
        Assert.All(jars, j => Assert.Equal(0, j.Balance));
    }

    [Fact]
    public async Task OldChildWithoutJars_GetsThemOnlyOnce()
    {
        var (_, child) = await CreateFamilyAsync();
        _context.JarTable.RemoveRange(_context.JarTable);
        await _context.SaveChangesAsync();

        await _jarService.GetJarsAsync(child.ID);
        var jars = await _jarService.GetJarsAsync(child.ID);

        Assert.Equal(4, jars.Count);
    }

    [Fact]
    public async Task Dashboard_CountsApprovedTaskAndFinnies()
    {
        var (parent, child) = await CreateFamilyAsync();
        await _parentService.CreateTaskAsync(parent.ID, "Dishes", "Wash dishes", child.ID, 30);
        var progress = (await _childService.GetChildTasksAsync(child.ID)).Single();
        await _childService.MarkTaskDoneAsync(child.ID, progress.ID);
        Assert.True((await _parentService.ApproveTaskAsync(parent.ID, progress.ID)).Succeeded);

        var stats = (await _dashboardService.GetChildrenAsync(parent.ID)).Single();
        var weeklyTotals = await _dashboardService.GetWeeklyTotalsAsync(parent.ID);

        Assert.Equal(1, stats.ApprovedTasksThisWeek);
        Assert.Equal(1, weeklyTotals.ApprovedTasks);
        Assert.Equal(30, weeklyTotals.FinniesEarned);
        Assert.Equal(4, stats.Jars.Count);
    }
}
