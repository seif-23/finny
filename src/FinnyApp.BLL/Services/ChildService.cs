using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace FinnyApp.BLL.Services
{
    public class ChildService
    {
        private readonly DataContext _context;
        private readonly IPasswordHasher<Parent> _hasher;
        public ChildService(DataContext context, IPasswordHasher<Parent> hasher)
        {
            _context = context;
            _hasher = hasher;
        }

        // Login
        public async Task<Child?> Login(string email, string pin)
        {
            var parent = await _context.ParentTable.FirstOrDefaultAsync(u => u.Email == email);
            var child = await _context.ChildTable.FirstOrDefaultAsync(u => u.PIN == pin && u.Parent == parent);
            if (child != null)
            {
                return child;
            }
            return null;
        }

        // Child Actions
        public async Task<DAL.Database.Entities.Task?> FinishTask(string taskID, Child? child)
        {
            var task = await _context.TaskTable.FirstOrDefaultAsync(t => t.ID.ToString() == taskID);
            if (task != null)
            {
                var progress = new ChildTaskProgress
                {
                    Child = child,
                    Task = task,
                    Status = true
                };
                _context.ChildTaskProgressTable.Add(progress);
                await _context.SaveChangesAsync();
                return task;
            }
            return null;
        }
        public async Task<Goal?> FinishGoal()
        {
            return null;
        }

        // Getters
        public async Task<Child?> GetChildById(int id)
        {
            var child = await _context.ChildTable.FirstOrDefaultAsync(c => c.ID == id);
            return child;
        }
        public async Task<IEnumerable<DAL.Database.Entities.Task>> GetTasks()
        {
            var tasks = await _context.TaskTable.ToListAsync();
            return tasks;
        }
        public async Task<IEnumerable<Goal>> GetGoals()
        {
            return null;
        }
    }
}
