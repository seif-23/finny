using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;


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

        public async Task<Parent> CreateParent(string name, string email, string password)
        {
            
            var parent = new Parent { Name = name, Email = email, Password = password };
            var hashedPassword = _hasher.HashPassword(parent, password);
            parent.Password = hashedPassword;
            _context.ParentTable.Add(parent);
            await _context.SaveChangesAsync();
            return parent;
        }

        public async Task<Parent> Login(string email, string password)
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

        public async Task<Parent> GetParentByEmail(string email)
        {
            return await _context.ParentTable.FirstOrDefaultAsync(n => n.Email == email);
        }

        public async Task<Parent> GetParentById(int id)
        {
            return await _context.ParentTable.FirstOrDefaultAsync(n => n.ID == id);
        }

        public async Task<Child> CreateChild(string name, string pin, Parent parent)
        {
            var child = new Child { Name = name, PIN = pin, Parent = parent };
            _context.ChildTable.Add(child);
            await _context.SaveChangesAsync();
            return child;
        }

        public async Task<DAL.Database.Entities.Task> CreateTask(string? title, string? detail, Parent parent)
        {
            var task = new DAL.Database.Entities.Task { Parent = parent, Title = title, Description = detail };
            _context.TaskTable.Add(task);
            await _context.SaveChangesAsync();
            return task;
        }

        public async Task<Goal> CreateGoal(string? title, int amount, Parent parent)
        {
            var goal = new Goal { Parent = parent, Title = title, TaskAmountToFinish = amount };
            _context.GoalTable.Add(goal);
            await _context.SaveChangesAsync();
            return goal;
        }


        /*
        public async Task<SubUser> CreateChild(string name, string pin, User user)
        {
            if (_context.UserTable.Select(n => n.Email).FirstOrDefault() == user.Email)
            {
                var kid = new SubUser { Name = name, PIN = pin, User = user };
                _context.SubUserTable.Add(kid);
                await _context.SaveChangesAsync();
                return kid;
            }

            return null;
        }

        public async Task CreateTask(string? title, string? detail)
        {
            var parent = await _context.ParentTable.FirstOrDefaultAsync(n => n.Email == "dal@mail.com");

            var task = new DAL.Entities.Task { Parent = parent, Title = title, Description = detail };
            _context.TaskTable.Add(task);
            await _context.SaveChangesAsync();
        }

        public async System.Threading.Tasks.Task CreateGoal(string? title, int amount)
        {
            var parent = await _context.ParentTable.FirstOrDefaultAsync(n => n.Email == "dal@mail.com");

            var goal = new Goal { Parent = parent, Title = title, TaskAmountToFinish = amount };
            _context.GoalTable.Add(goal);
            await _context.SaveChangesAsync();
        }
        */
    } 
}