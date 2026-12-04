using FinnyApp.BLL.Interfaces;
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

        public async Task UpdatePercentagesAsync(int childId, int save, int spend, int give, int invest)
        {
            if (save < 0 || spend < 0 || give < 0 || invest < 0 || save + spend + give + invest != 100)
            {
            }

            await EnsureJarsAsync(childId);
            await _context.SaveChangesAsync();
            var jars = await _context.JarTable.Where(jar => jar.ChildID == childId).ToListAsync();
            if (jars.Count != 4)
            {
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
