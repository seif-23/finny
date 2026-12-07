using System.Data;
using FinnyApp.BLL.Interfaces;
using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services;

public class JarService : IJarService
{
    private readonly DataContext _context;

    public JarService(DataContext context)
    {
        _context = context;
    }

    public Task<List<Jar>> GetJarsAsync(int childId) => GetChildJarsAsync(childId);

    public async Task<List<Jar>> GetChildJarsAsync(int childId)
    {
        var jars = await _context.JarTable.AsNoTracking().Where(jar => jar.ChildID == childId)
            .OrderBy(jar => jar.Type).ToListAsync();
        if (jars.Count > 0) return jars;

        var child = await _context.ChildTable.FindAsync(childId);
        if (child == null) return jars;
        var save = child.Finnies * 40 / 100;
        var spend = child.Finnies * 30 / 100;
        var give = child.Finnies * 10 / 100;
        var invest = child.Finnies - save - spend - give;
        _context.JarTable.AddRange(
            new Jar { Child = child, Type = JarType.Save, Percentage = 40, Balance = save },
            new Jar { Child = child, Type = JarType.Spend, Percentage = 30, Balance = spend },
            new Jar { Child = child, Type = JarType.Give, Percentage = 10, Balance = give },
            new Jar { Child = child, Type = JarType.Invest, Percentage = 20, Balance = invest });
        await _context.SaveChangesAsync();
        return await _context.JarTable.AsNoTracking().Where(jar => jar.ChildID == childId)
            .OrderBy(jar => jar.Type).ToListAsync();
    }

    /// <summary>
    /// Changes how future task rewards are split between the four jars.
    /// Existing jar balances are not changed.
    /// </summary>
    public async Task<ServiceResult<bool>> UpdatePercentagesAsync(int parentId, int childId, int save, int spend, int give, int invest)
    {
        var values = new[] { save, spend, give, invest };
        if (values.Any(value => value < 0 || value > 100))
            return ServiceResult<bool>.Failure("Each jar percentage must be a whole number between 0 and 100.");
        var total = values.Sum();
        if (total != 100)
            return ServiceResult<bool>.Failure($"The four jar percentages must add up to exactly 100%. They currently add up to {total}%.");
        if (!await _context.ChildTable.AnyAsync(child => child.ID == childId && child.ParentID == parentId))
            return ServiceResult<bool>.Failure("Child was not found.");

        await GetChildJarsAsync(childId);
        var jars = await _context.JarTable.Where(jar => jar.ChildID == childId).ToListAsync();
        if (jars.Count != 4 || jars.Select(jar => jar.Type).Distinct().Count() != 4)
            return ServiceResult<bool>.Failure("This child's jars could not be loaded.");

        jars.Single(jar => jar.Type == JarType.Save).Percentage = save;
        jars.Single(jar => jar.Type == JarType.Spend).Percentage = spend;
        jars.Single(jar => jar.Type == JarType.Give).Percentage = give;
        jars.Single(jar => jar.Type == JarType.Invest).Percentage = invest;
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Success(true);
    }

    public async Task<bool> TransferAsync(int childId, JarType from, JarType to, int amount)
    {
        if (amount <= 0 || from == to) return false;
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var sourceUpdated = await _context.JarTable.Where(jar => jar.ChildID == childId && jar.Type == from && jar.Balance >= amount)
            .ExecuteUpdateAsync(update => update.SetProperty(jar => jar.Balance, jar => jar.Balance - amount));
        if (sourceUpdated != 1) return false;

        var destinationUpdated = await _context.JarTable.Where(jar => jar.ChildID == childId && jar.Type == to)
            .ExecuteUpdateAsync(update => update.SetProperty(jar => jar.Balance, jar => jar.Balance + amount));
        if (destinationUpdated != 1) return false;

        await transaction.CommitAsync();
        return true;
    }
}
