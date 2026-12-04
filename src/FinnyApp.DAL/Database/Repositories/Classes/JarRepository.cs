using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using FinnyApp.DAL.Database.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.DAL.Database.Repositories.Classes
{
    public class JarRepository : IJarRepository
    {
        private readonly DataContext context;

        public JarRepository(DataContext _context)
        {
            context = _context;
        }

        public async Task<bool> ChildExistsAsync(int childId)
        {
            return await context.ChildTable.AnyAsync(c => c.ID == childId);
        }

        public async Task<List<Jar>> GetByChildIdAsync(int childId)
        {
            return await context.JarTable
                .Where(j => j.ChildID == childId)
                .OrderBy(j => j.Type)
                .ToListAsync();
        }

        public void Add(Jar jar)
        {
            context.JarTable.Add(jar);
        }

        public async Task SaveAsync()
        {
            await context.SaveChangesAsync();
        }
    }
}
