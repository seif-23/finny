using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services
{
    public class JarService
    {
        private readonly DContext _context;

        public JarService(DContext context)
        {
            _context = context;
        }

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

            var save = jars.First(j => j.Type == JarType.Save);
            var spend = jars.First(j => j.Type == JarType.Spend);
            var give = jars.First(j => j.Type == JarType.Give);
            var invest = jars.First(j => j.Type == JarType.Invest);

            var saveAmount = amount * save.Percentage / 100;
            var spendAmount = amount * spend.Percentage / 100;
            var giveAmount = amount * give.Percentage / 100;
            var investAmount = amount - saveAmount - spendAmount - giveAmount;

            save.Balance += saveAmount;
            spend.Balance += spendAmount;
            give.Balance += giveAmount;
            invest.Balance += investAmount;

            await _context.SaveChangesAsync();
        }

        public async Task<ServiceResult> TransferAsync(int childId, JarType sourceType, JarType destinationType, int amount)
        {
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

            source.Balance -= amount;
            destination.Balance += amount;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return ServiceResult.Success();
        }
    }
}
