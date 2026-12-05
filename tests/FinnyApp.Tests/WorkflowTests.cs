using FinnyApp.BLL.Services;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FinnyApp.Tests;

public class WorkflowTests : IAsyncLifetime
{
    private readonly string _dbName = $"FinnyAppTest_{Guid.NewGuid():N}";
    private DataContext _context = null!;
    private IPasswordHasher<Parent> _parentHasher = null!;
    private IPasswordHasher<Child> _childHasher = null!;
    private AuthService _authService = null!;
    private ParentService _parentService = null!;
    private ChildService _childService = null!;

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<DataContext>()
            .UseSqlServer($"Server=(localdb)\\mssqllocaldb;Database={_dbName};Trusted_Connection=True;MultipleActiveResultSets=true")
            .Options;

        _context = new DataContext(options);
        await _context.Database.MigrateAsync();

        _parentHasher = new PasswordHasher<Parent>();
        _childHasher = new PasswordHasher<Child>();
        _authService = new AuthService(_context, _parentHasher, _childHasher);
        _parentService = new ParentService(_context, _childHasher);
        _childService = new ChildService(_context);
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    [Fact]
    public void ModelSnapshot_HasNoPendingModelChanges()
    {
        Assert.False(_context.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task CreateTaskForChildren_AssignsOnlySelectedChildren_AndRejectsInvalidSelections()
    {
        var p1 = (await _authService.RegisterParentAsync("Parent", "multi@example.com", "StrongPass123")).Data!;
        var p2 = (await _authService.RegisterParentAsync("Other", "multi_other@example.com", "StrongPass123")).Data!;
        var kid1 = (await _parentService.CreateChildAsync(p1.ID, "Kid One", "1234")).Data!;
        var kid2 = (await _parentService.CreateChildAsync(p1.ID, "Kid Two", "5678")).Data!;
        var kid3 = (await _parentService.CreateChildAsync(p1.ID, "Kid Three", "9012")).Data!;
        var strangerKid = (await _parentService.CreateChildAsync(p2.ID, "Stranger", "3456")).Data!;

        // One task assigned to two children at once
        var created = await _parentService.CreateTaskForChildrenAsync(
            p1.ID, "Clean Room", "Put toys away", new[] { kid1.ID, kid2.ID }, 20);
        Assert.True(created.Succeeded);

        var kid1Tasks = await _childService.GetChildTasksAsync(kid1.ID);
        var kid2Tasks = await _childService.GetChildTasksAsync(kid2.ID);
        var kid3Tasks = await _childService.GetChildTasksAsync(kid3.ID);

        Assert.Single(kid1Tasks);
        Assert.Single(kid2Tasks);
        Assert.Empty(kid3Tasks);
        Assert.Equal(TaskProgressStatus.Assigned, kid1Tasks[0].Status);

        // Empty selection is rejected
        var none = await _parentService.CreateTaskForChildrenAsync(
            p1.ID, "Nobody", "No child selected", Array.Empty<int>(), 5);
        Assert.False(none.Succeeded);

        // A child from another family is rejected, and no task is created at all
        var tasksBefore = await _context.TaskTable.CountAsync();
        var cross = await _parentService.CreateTaskForChildrenAsync(
            p1.ID, "Hack", "Other family child", new[] { kid1.ID, strangerKid.ID }, 5);
        Assert.False(cross.Succeeded);
        Assert.Equal(tasksBefore, await _context.TaskTable.CountAsync());
        Assert.Empty(await _childService.GetChildTasksAsync(strangerKid.ID));
    }

    [Fact]
    public async Task AssignTaskToChildren_IsIdempotent_KeepsProgress_AndUniqueIndexBlocksDuplicates()
    {
        var p1 = (await _authService.RegisterParentAsync("Parent", "assign@example.com", "StrongPass123")).Data!;
        var p2 = (await _authService.RegisterParentAsync("Other", "assign_other@example.com", "StrongPass123")).Data!;
        var kid1 = (await _parentService.CreateChildAsync(p1.ID, "Kid One", "1234")).Data!;
        var kid2 = (await _parentService.CreateChildAsync(p1.ID, "Kid Two", "5678")).Data!;
        var strangerKid = (await _parentService.CreateChildAsync(p2.ID, "Stranger", "3456")).Data!;

        // Task starts assigned to kid1 only, and kid1 completes it
        var task = (await _parentService.CreateTaskAsync(p1.ID, "Dishes", "Wash dishes", kid1.ID, 15)).Data!;
        var progress = (await _childService.GetChildTasksAsync(kid1.ID)).Single();
        Assert.True((await _childService.MarkTaskDoneAsync(kid1.ID, progress.ID)).Succeeded);

        // Assign to kid1 (already has it) and kid2 (new)
        var assign = await _parentService.AssignTaskToChildrenAsync(p1.ID, task.ID, new[] { kid1.ID, kid2.ID });
        Assert.True(assign.Succeeded);

        // kid1 keeps one record and his progress is NOT reset
        var kid1Tasks = await _childService.GetChildTasksAsync(kid1.ID);
        Assert.Single(kid1Tasks);
        Assert.Equal(TaskProgressStatus.Done, kid1Tasks[0].Status);

        // kid2 received the task
        var kid2Tasks = await _childService.GetChildTasksAsync(kid2.ID);
        Assert.Single(kid2Tasks);
        Assert.Equal(TaskProgressStatus.Assigned, kid2Tasks[0].Status);

        // Calling again changes nothing
        var again = await _parentService.AssignTaskToChildrenAsync(p1.ID, task.ID, new[] { kid1.ID, kid2.ID });
        Assert.True(again.Succeeded);
        Assert.Equal(2, await _context.ChildTaskProgressTable.CountAsync(p => p.TaskID == task.ID));

        // Another parent cannot assign this task, and a stranger's child is rejected
        Assert.False((await _parentService.AssignTaskToChildrenAsync(p2.ID, task.ID, new[] { strangerKid.ID })).Succeeded);
        Assert.False((await _parentService.AssignTaskToChildrenAsync(p1.ID, task.ID, new[] { strangerKid.ID })).Succeeded);

        // The unique index rejects a direct duplicate insert
        var taskEntity = await _context.TaskTable.FirstAsync(t => t.ID == task.ID);
        var kid1Entity = await _context.ChildTable.FirstAsync(c => c.ID == kid1.ID);
        _context.ChildTaskProgressTable.Add(new ChildTaskProgress { Task = taskEntity, Child = kid1Entity });
        await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync());
    }

    [Fact]
    public async Task EndToEnd_Auth_Task_Approval_And_Finnies_Ledger()
    {
        // 1. Parent registration + password hashing + unique email check
        var reg1 = await _authService.RegisterParentAsync("Parent One", "p1@example.com", "StrongPass123");
        Assert.True(reg1.Succeeded);
        Assert.NotNull(reg1.Data);
        Assert.NotEqual("StrongPass123", reg1.Data!.Password);

        var dupReg = await _authService.RegisterParentAsync("Duplicate", "P1@example.com", "StrongPass123");
        Assert.False(dupReg.Succeeded);

        var reg2 = await _authService.RegisterParentAsync("Parent Two", "p2@example.com", "OtherPass123");
        Assert.True(reg2.Succeeded);

        // 2. Parent login
        var loggedInParent = await _authService.AuthenticateParentAsync("p1@example.com", "StrongPass123");
        Assert.NotNull(loggedInParent);
        Assert.Equal(reg1.Data.ID, loggedInParent!.ID);
        Assert.Null(await _authService.AuthenticateParentAsync("p1@example.com", "WrongPass"));

        // 3. Child creation + PIN hashing + 4-digit validation
        var badPin = await _parentService.CreateChildAsync(reg1.Data.ID, "Kid Bad", "12");
        Assert.False(badPin.Succeeded);

        var child1Res = await _parentService.CreateChildAsync(reg1.Data.ID, "Sara", "1234");
        Assert.True(child1Res.Succeeded);
        Assert.NotEqual("1234", child1Res.Data!.PIN);

        var child2Res = await _parentService.CreateChildAsync(reg2.Data!.ID, "Omar", "5678");
        Assert.True(child2Res.Succeeded);

        // 4. Child PIN login is scoped strictly to the parent family
        var authedChild1 = await _authService.AuthenticateChildAsync("p1@example.com", "1234");
        Assert.NotNull(authedChild1);
        Assert.Equal(child1Res.Data.ID, authedChild1!.ID);

        // Wrong or cross-family PINs must NEVER authenticate
        Assert.Null(await _authService.AuthenticateChildAsync("p1@example.com", "9999"));
        Assert.Null(await _authService.AuthenticateChildAsync("p2@example.com", "1234"));

        // 5. Task creation & assignment + ownership isolation
        var taskRes = await _parentService.CreateTaskAsync(reg1.Data.ID, "Clean Room", "Put toys away", child1Res.Data.ID, 25);
        Assert.True(taskRes.Succeeded);

        // Parent 2 cannot update or delete Parent 1's task
        var unauthUpdate = await _parentService.UpdateTaskAsync(reg2.Data.ID, taskRes.Data!.ID, "Hacked", "Hacked", child2Res.Data!.ID, 999);
        Assert.False(unauthUpdate.Succeeded);
        var unauthDelete = await _parentService.DeleteTaskAsync(reg2.Data.ID, taskRes.Data.ID);
        Assert.False(unauthDelete.Succeeded);

        // 6. Child views tasks & marks done
        var childTasks = await _childService.GetChildTasksAsync(child1Res.Data.ID);
        Assert.Single(childTasks);
        var progress = childTasks[0];
        Assert.Equal(TaskProgressStatus.Assigned, progress.Status);

        var markDone = await _childService.MarkTaskDoneAsync(child1Res.Data.ID, progress.ID);
        Assert.True(markDone.Succeeded);

        // 7. Parent approves task -> Finnies credited + transaction logged
        var pending = await _parentService.GetPendingApprovalsAsync(reg1.Data.ID);
        Assert.Single(pending);

        var approve = await _parentService.ApproveTaskAsync(reg1.Data.ID, progress.ID);
        Assert.True(approve.Succeeded);

        // Double approval must fail
        var doubleApprove = await _parentService.ApproveTaskAsync(reg1.Data.ID, progress.ID);
        Assert.False(doubleApprove.Succeeded);

        var updatedChild = await _childService.GetChildByIdAsync(child1Res.Data.ID);
        Assert.Equal(25, updatedChild!.Finnies);

        var jarService = new JarService(_context);
        var jars = await jarService.GetJarsAsync(child1Res.Data.ID);
        Assert.Equal(25, jars.Sum(j => j.Balance));
        Assert.Equal(10, jars.Single(j => j.Type == JarType.Save).Balance);
        Assert.Equal(7, jars.Single(j => j.Type == JarType.Spend).Balance);
        Assert.Equal(2, jars.Single(j => j.Type == JarType.Give).Balance);
        Assert.Equal(6, jars.Single(j => j.Type == JarType.Invest).Balance);

        var transactions = await _childService.GetChildTransactionsAsync(child1Res.Data.ID);
        Assert.Single(transactions);
        Assert.Equal(25, transactions[0].Amount);
    }

    [Fact]
    public async Task ApproveTask_ConcurrentRequests_CreditsOnceAndMaintainsLedgerConsistency()
    {
        var p1 = (await _authService.RegisterParentAsync("Parent", "conc@example.com", "StrongPass123")).Data!;
        var p2 = (await _authService.RegisterParentAsync("Other", "other_conc@example.com", "StrongPass123")).Data!;
        var child = (await _parentService.CreateChildAsync(p1.ID, "Kid", "1234")).Data!;
        var task = (await _parentService.CreateTaskAsync(p1.ID, "Sweep", "Sweep floor", child.ID, 50)).Data!;
        var progress = (await _childService.GetChildTasksAsync(child.ID)).Single();

        // Cannot approve Assigned task
        var approveAssigned = await _parentService.ApproveTaskAsync(p1.ID, progress.ID);
        Assert.False(approveAssigned.Succeeded);

        Assert.True((await _childService.MarkTaskDoneAsync(child.ID, progress.ID)).Succeeded);

        // Cross-parent approval must fail
        var crossParentApprove = await _parentService.ApproveTaskAsync(p2.ID, progress.ID);
        Assert.False(crossParentApprove.Succeeded);

        // Concurrent approval against SQL Server LocalDB using independent DbContexts
        var connStr = $"Server=(localdb)\\mssqllocaldb;Database={_dbName};Trusted_Connection=True;MultipleActiveResultSets=true";
        DataContext NewCtx() => new(new DbContextOptionsBuilder<DataContext>().UseSqlServer(connStr).Options);

        using var barrier = new Barrier(2);
        var t1 = Task.Run(async () =>
        {
            await using var ctx = NewCtx();
            var svc = new ParentService(ctx, _childHasher);
            barrier.SignalAndWait();
            return await svc.ApproveTaskAsync(p1.ID, progress.ID);
        });
        var t2 = Task.Run(async () =>
        {
            await using var ctx = NewCtx();
            var svc = new ParentService(ctx, _childHasher);
            barrier.SignalAndWait();
            return await svc.ApproveTaskAsync(p1.ID, progress.ID);
        });

        var results = await Task.WhenAll(t1, t2);
        Assert.Equal(1, results.Count(r => r.Succeeded));
        Assert.Equal(1, results.Count(r => !r.Succeeded));

        await using var verifyCtx = NewCtx();
        var updatedChild = await verifyCtx.ChildTable.AsNoTracking().FirstAsync(c => c.ID == child.ID);
        var ledger = await verifyCtx.FinniesTransactionTable.AsNoTracking().Where(t => t.ChildID == child.ID).ToListAsync();
        Assert.Equal(50, updatedChild.Finnies);
        Assert.Single(ledger);
        Assert.Equal(ledger.Sum(t => t.Amount), updatedChild.Finnies);
    }

    [Fact]
    public async Task RejectTask_DoesNotCreditFinnies_AndAllowsResubmit()
    {
        var p = (await _authService.RegisterParentAsync("Parent", "rej@example.com", "StrongPass123")).Data!;
        var child = (await _parentService.CreateChildAsync(p.ID, "Kid", "4321")).Data!;
        await _parentService.CreateTaskAsync(p.ID, "Dishes", "Wash dishes", child.ID, 30);
        var progress = (await _childService.GetChildTasksAsync(child.ID)).Single();

        Assert.True((await _childService.MarkTaskDoneAsync(child.ID, progress.ID)).Succeeded);
        Assert.True((await _parentService.RejectTaskAsync(p.ID, progress.ID)).Succeeded);

        var afterRejectChild = await _childService.GetChildByIdAsync(child.ID);
        var afterRejectTx = await _childService.GetChildTransactionsAsync(child.ID);
        Assert.Equal(0, afterRejectChild!.Finnies);
        Assert.Empty(afterRejectTx);

        // Cannot approve a rejected task directly
        Assert.False((await _parentService.ApproveTaskAsync(p.ID, progress.ID)).Succeeded);

        // Child can re-submit rejected task
        Assert.True((await _childService.MarkTaskDoneAsync(child.ID, progress.ID)).Succeeded);
        Assert.True((await _parentService.ApproveTaskAsync(p.ID, progress.ID)).Succeeded);

        await using var verifyCtx = new DataContext(new DbContextOptionsBuilder<DataContext>()
            .UseSqlServer($"Server=(localdb)\\mssqllocaldb;Database={_dbName};Trusted_Connection=True;MultipleActiveResultSets=true").Options);
        var finalChild = await verifyCtx.ChildTable.AsNoTracking().FirstAsync(c => c.ID == child.ID);
        Assert.Equal(30, finalChild.Finnies);
        Assert.Single(await verifyCtx.FinniesTransactionTable.AsNoTracking().Where(t => t.ChildID == child.ID).ToListAsync());
    }

    [Fact]
    public async Task RewardRedeem_DeductsFinniesOnceAndCreatesSelectionAndLedgerEntry()
    {
        var parent = (await _authService.RegisterParentAsync("Reward Parent", "reward@example.com", "StrongPass123")).Data!;
        var child = (await _parentService.CreateChildAsync(parent.ID, "Reward Kid", "1234")).Data!;

        await _parentService.CreateTaskAsync(parent.ID, "Reward Task", "Earn reward money", child.ID, 100);
        var progress = (await _childService.GetChildTasksAsync(child.ID)).Single();
        Assert.True((await _childService.MarkTaskDoneAsync(child.ID, progress.ID)).Succeeded);
        Assert.True((await _parentService.ApproveTaskAsync(parent.ID, progress.ID)).Succeeded);

        var reward = (await _parentService.CreateRewardAsync(parent.ID, "Movie Night", 80)).Data!;
        Assert.True((await _childService.RedeemRewardAsync(child.ID, reward.ID)).Succeeded);

        var updatedChild = await _childService.GetChildByIdAsync(child.ID);
        Assert.Equal(20, updatedChild!.Finnies);

        var selections = await _context.ChildRewardSelectionTable.Where(s => s.ChildID == child.ID).ToListAsync();
        Assert.Single(selections);
        Assert.Equal(reward.ID, selections[0].RewardID);
        Assert.Single(await _parentService.GetPendingRewardSelectionsAsync(parent.ID));
        Assert.True((await _parentService.ApproveRewardSelectionAsync(parent.ID, selections[0].ID)).Succeeded);
        Assert.Empty(await _parentService.GetPendingRewardSelectionsAsync(parent.ID));

        var ledger = await _childService.GetChildTransactionsAsync(child.ID);
        Assert.Equal(2, ledger.Count);
        Assert.Contains(ledger, t => t.Amount == -80);

        Assert.False((await _childService.RedeemRewardAsync(child.ID, reward.ID)).Succeeded);
    }

    [Fact]
    public async Task Sandbox_BuyAndSell_UsesInvestJarAndTracksHoldings()
    {
        var parent = (await _authService.RegisterParentAsync("Sandbox Parent", "sandbox@example.com", "StrongPass123")).Data!;
        var child = (await _parentService.CreateChildAsync(parent.ID, "Sandbox Kid", "1234")).Data!;

        var jarService = new JarService(_context);
        await jarService.GetJarsAsync(child.ID);
        var investJar = await _context.JarTable.SingleAsync(j => j.ChildID == child.ID && j.Type == JarType.Invest);
        investJar.Balance = 100;
        await _context.SaveChangesAsync();

        var sandbox = new SandboxService(_context);
        var asset = (await sandbox.GetAssetsAsync()).First();

        Assert.True((await sandbox.BuyAsync(child.ID, asset.ID, 1m)).Succeeded);
        Assert.Single(await sandbox.GetHoldingsAsync(child.ID));

        Assert.True((await sandbox.SellAsync(child.ID, asset.ID, 1m)).Succeeded);
        Assert.Empty(await sandbox.GetHoldingsAsync(child.ID));

        var updatedInvestJar = await _context.JarTable.SingleAsync(j => j.ChildID == child.ID && j.Type == JarType.Invest);
        Assert.True(updatedInvestJar.Balance >= 90);
    }

    [Fact]
    public async Task ChildLogin_HandlesUniquePinsWithoutChildNames()
    {
        var p = (await _authService.RegisterParentAsync("Parent", "pins@example.com", "StrongPass123")).Data!;
        var c1 = (await _parentService.CreateChildAsync(p.ID, "Ali", "1111")).Data!;
        var c2 = (await _parentService.CreateChildAsync(p.ID, "Ali", "2222")).Data!;
        var duplicatePin = await _parentService.CreateChildAsync(p.ID, "Mona", "1111");

        Assert.False(duplicatePin.Succeeded);

        var authC1 = await _authService.AuthenticateChildAsync("pins@example.com", "1111");
        var authC2 = await _authService.AuthenticateChildAsync("pins@example.com", "2222");

        Assert.Equal(c1.ID, authC1?.ID);
        Assert.Equal(c2.ID, authC2?.ID);
        Assert.Null(await _authService.AuthenticateChildAsync("pins@example.com", "9999"));
    }

    [Fact]
    public async Task ApprovedTasks_UpdateChildAndFamilyGoalProgress()
    {
        var parent = (await _authService.RegisterParentAsync("Goal Parent", "goal@example.com", "StrongPass123")).Data!;
        var childOne = (await _parentService.CreateChildAsync(parent.ID, "One", "1234")).Data!;
        var childTwo = (await _parentService.CreateChildAsync(parent.ID, "Two", "5678")).Data!;
        var ownGoal = (await _parentService.CreateGoalAsync(parent.ID, "Read a book", 1, childOne.ID)).Data!;
        var familyGoal = (await _parentService.CreateGoalAsync(parent.ID, "Family reading", 2, null)).Data!;

        var firstTask = (await _parentService.CreateTaskAsync(parent.ID, "Read", "Read one chapter", childOne.ID, 5)).Data!;
        var firstProgress = (await _childService.GetChildTasksAsync(childOne.ID)).Single(item => item.TaskID == firstTask.ID);
        Assert.True((await _childService.MarkTaskDoneAsync(childOne.ID, firstProgress.ID)).Succeeded);
        Assert.True((await _parentService.ApproveTaskAsync(parent.ID, firstProgress.ID)).Succeeded);

        var childOneGoals = await _childService.GetChildGoalsAsync(childOne.ID);
        Assert.Equal(1, childOneGoals.Single(item => item.GoalID == ownGoal.ID).TasksProgress);
        Assert.Equal(1, childOneGoals.Single(item => item.GoalID == familyGoal.ID).TasksProgress);
        Assert.Equal(0, (await _childService.GetChildGoalsAsync(childTwo.ID)).Single(item => item.GoalID == familyGoal.ID).TasksProgress);

        var secondTask = (await _parentService.CreateTaskAsync(parent.ID, "Read again", "Read another chapter", childTwo.ID, 5)).Data!;
        var secondProgress = (await _childService.GetChildTasksAsync(childTwo.ID)).Single(item => item.TaskID == secondTask.ID);
        Assert.True((await _childService.MarkTaskDoneAsync(childTwo.ID, secondProgress.ID)).Succeeded);
        Assert.True((await _parentService.ApproveTaskAsync(parent.ID, secondProgress.ID)).Succeeded);
        Assert.Equal(1, (await _childService.GetChildGoalsAsync(childTwo.ID)).Single(item => item.GoalID == familyGoal.ID).TasksProgress);
    }

    [Fact]
    public async Task JarTransfer_MovesBalanceAndRejectsOverspending()
    {
        var parent = (await _authService.RegisterParentAsync("Jar Parent", "transfer@example.com", "StrongPass123")).Data!;
        var child = (await _parentService.CreateChildAsync(parent.ID, "Jar Kid", "1234")).Data!;
        var saveJar = await _context.JarTable.SingleAsync(jar => jar.ChildID == child.ID && jar.Type == JarType.Save);
        saveJar.Balance = 15;
        await _context.SaveChangesAsync();

        var jarService = new JarService(_context);
        Assert.True(await jarService.TransferAsync(child.ID, JarType.Save, JarType.Give, 10));
        Assert.False(await jarService.TransferAsync(child.ID, JarType.Save, JarType.Give, 10));
        Assert.False(await jarService.TransferAsync(child.ID, JarType.Save, JarType.Save, 1));

        var jars = await jarService.GetChildJarsAsync(child.ID);
        Assert.Equal(5, jars.Single(jar => jar.Type == JarType.Save).Balance);
        Assert.Equal(10, jars.Single(jar => jar.Type == JarType.Give).Balance);
    }
}
