using FinnyApp.BLL.Interfaces;
using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services
{
    public class JarService : IJarService
    {
        private readonly DataContext _context;

        public JarService(DataContext context)
        {
            _context = context;
        }

        // Satisfies IJarService (used by DashboardService); main's GetJarsAsync already
        // creates the 4 default jars once if the child has none.
        public Task<List<Jar>> GetChildJarsAsync(int childId) => GetJarsAsync(childId);

        public async Task<List<Jar>> GetJarsAsync(int childId)
        {
            await EnsureJarsAsync(childId);
            await _context.SaveChangesAsync();
            return await _context.JarTable
                .Where(j => j.ChildID == childId)
                .OrderBy(j => j.Type)
                .ToListAsync();
        }

        public async Task EnsureJarsAsync(int childId)
        {
            var childExists = await _context.ChildTable.AnyAsync(c => c.ID == childId);
            if (!childExists)
            {
                return;
            }

            var existingTypes = await _context.JarTable
                .Where(j => j.ChildID == childId)
                .Select(j => j.Type)
                .ToHashSetAsync();

            var child = await _context.ChildTable.FirstAsync(c => c.ID == childId);
            foreach (var defaults in new[]
            {
                (JarType.Save, 40),
                (JarType.Spend, 30),
                (JarType.Give, 10),
                (JarType.Invest, 20)
            })
            {
                if (!existingTypes.Contains(defaults.Item1))
                {
                    _context.JarTable.Add(new Jar
                    {
                        Child = child,
                        ChildID = childId,
                        Type = defaults.Item1,
                        Balance = 0,
                        Percentage = defaults.Item2
                    });
                }
            }
        }

        public async Task DistributeAsync(int childId, int amount)
        {
            await EnsureJarsAsync(childId);
            await _context.SaveChangesAsync();

            var jars = await _context.JarTable
                .Where(j => j.ChildID == childId)
                .ToListAsync();

            var saveAmount = amount * jars.Single(j => j.Type == JarType.Save).Percentage / 100;
            var spendAmount = amount * jars.Single(j => j.Type == JarType.Spend).Percentage / 100;
            var giveAmount = amount * jars.Single(j => j.Type == JarType.Give).Percentage / 100;
            var investAmount = amount - saveAmount - spendAmount - giveAmount;

            foreach (var (type, share) in new[]
            {
                (JarType.Save, saveAmount),
                (JarType.Spend, spendAmount),
                (JarType.Give, giveAmount),
                (JarType.Invest, investAmount)
            })
            {
                var jar = jars.Single(j => j.Type == type);
                jar.Balance += share;
            }

            await _context.SaveChangesAsync();
        }

        public async Task<ServiceResult> UpdatePercentagesAsync(int childId, int save, int spend, int give, int invest)
        {
            if (save < 0 || spend < 0 || give < 0 || invest < 0 || save + spend + give + invest != 100)
            {
                return ServiceResult.Fail("Jar percentages must be non-negative and total exactly 100%.");
            }

            await EnsureJarsAsync(childId);
            await _context.SaveChangesAsync();
            var jars = await _context.JarTable.Where(jar => jar.ChildID == childId).ToListAsync();
            if (jars.Count != 4)
            {
                return ServiceResult.Fail("Child jars could not be loaded.");
            }

            foreach (var jar in jars)
            {
                jar.Percentage = jar.Type switch
                {
                    JarType.Save => save,
                    JarType.Spend => spend,
                    JarType.Give => give,
                    JarType.Invest => invest,
                    _ => throw new InvalidOperationException("Unknown jar type.")
                };
            }

            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> TransferAsync(int childId, JarType sourceType, JarType destinationType, int amount)
        {
            if (!Enum.IsDefined(sourceType) || !Enum.IsDefined(destinationType))
            {
                return ServiceResult.Fail("Select valid source and destination jars.");
            }

            if (amount <= 0)
            {
                return ServiceResult.Fail("Transfer amount must be greater than zero.");
            }

            if (sourceType == destinationType)
            {
                return ServiceResult.Fail("Source and destination jars must be different.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            await EnsureJarsAsync(childId);
            await _context.SaveChangesAsync();

            var source = await _context.JarTable
                .FirstOrDefaultAsync(j => j.ChildID == childId && j.Type == sourceType);
            var destination = await _context.JarTable
                .FirstOrDefaultAsync(j => j.ChildID == childId && j.Type == destinationType);

            if (source == null || destination == null)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Jar account was not found.");
            }

            if (source.Balance < amount)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("The source jar does not have enough Finnies.");
            }

            var debitedRows = await _context.JarTable
                .Where(jar => jar.ID == source.ID && jar.Balance >= amount)
                .ExecuteUpdateAsync(setters => setters.SetProperty(jar => jar.Balance, jar => jar.Balance - amount));
            if (debitedRows == 0)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("The source jar does not have enough Finnies.");
            }

            await _context.JarTable
                .Where(jar => jar.ID == destination.ID)
                .ExecuteUpdateAsync(setters => setters.SetProperty(jar => jar.Balance, jar => jar.Balance + amount));

            await transaction.CommitAsync();
            return ServiceResult.Success();
        }

        public async Task<bool> DebitSpendJarAsync(int childId, int amount)
        {
            await EnsureJarsAsync(childId);
            await _context.SaveChangesAsync();
            var debitedRows = await _context.JarTable
                .Where(jar => jar.ChildID == childId && jar.Type == JarType.Spend && jar.Balance >= amount)
                .ExecuteUpdateAsync(setters => setters.SetProperty(jar => jar.Balance, jar => jar.Balance - amount));
            return debitedRows == 1;
        }
    }
}
