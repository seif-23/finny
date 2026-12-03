using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;


namespace FinnyApp.BLL.Services
{
    public class ParentService
    {
        private readonly DataContext _context;
        private readonly IPasswordHasher<Parent> _hasher;
        public ParentService(DataContext context, IPasswordHasher<Parent> hasher)
        {
            _context = context;
            _hasher = hasher;
        }

        // Login and Signup
        public async Task<Parent> SignUp(string name, string email, string password)
        {
            
            var parent = new Parent { Name = name, Email = email, Password = password };
            var hashedPassword = _hasher.HashPassword(parent, password);
            parent.Password = hashedPassword;
            _context.ParentTable.Add(parent);
            await _context.SaveChangesAsync();
            return parent;
        }
        public async Task<Parent?> Login(string email, string password)
        {
            var user = await _context.ParentTable.FirstOrDefaultAsync(u => u.Email == email);
            if (user != null)
            {
                var result = _hasher.VerifyHashedPassword(user, user.Password, password);
                if (result != PasswordVerificationResult.Failed)
                {
                    return user;
                }
            }
            return null;
        }

        // Parent Actions
        public async Task<Child> CreateChild(string name, string pin, Parent parent)
        {
            var child = new Child { Name = name, PIN = pin, Parent = parent };
            await _context.ChildTable.AddAsync(child);
            await _context.SaveChangesAsync();
            return child;
        }
        public async Task<DAL.Database.Entities.Task> CreateTask(string title, string detail, Parent parent)
        {
            var task = new DAL.Database.Entities.Task { Parent = parent, Title = title, Description = detail };
            _context.TaskTable.Add(task);
            await _context.SaveChangesAsync();
            return task;
        }
        public async Task<Goal> CreateGoal(string? title, int amount, Parent parent)
        {
            var goal = new Goal { Parent = parent, Title = title, FinTarget = amount };
            _context.GoalTable.Add(goal);
            await _context.SaveChangesAsync();
            return goal;
        }

        // Getters
        public async Task<Parent?> GetParentById(int id)
        {
            var parent = await _context.ParentTable.FirstOrDefaultAsync(p => p.ID == id);
            return parent;
        }
        public async Task<List<Child>> GetParentChildren(string parentID)
        {
            var children = await _context.ChildTable.Where(c => c.ParentID.ToString() == parentID).ToListAsync();
            return children;
        }

        public async Task<List<Goal>> GetGoals(int childID)
        {
            var goals = await _context.GoalTable
                .Join(_context.ChildTable, g => g.ParentID, c => c.ID, (g, c) => new { Goal = g, Child = c })
                .Where(j => j.Child.ID == childID)
                .Select(j => j.Goal)
                .ToListAsync();
            return goals;
        }

    } 
}