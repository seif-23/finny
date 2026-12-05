using FinnyApp.BLL;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FinnyApp.BLL.Interfaces;

namespace FinnyApp.BLL.Services
{
    public class AuthService: IAuthService
    {
        private readonly DataContext _context;
        private readonly IPasswordHasher<Parent> _parentHasher;

        public AuthService(DataContext context, IPasswordHasher<Parent> parentHasher)
        {
            _context = context;
            _parentHasher = parentHasher;
        }

        public async Task<Parent> ParentJoin(string name, string email, string password)
        {
            var parent = new Parent
            {
                Name = name,
                Email = email,
                Password = string.Empty
            };
            parent.Password = _parentHasher.HashPassword(parent, password);
            _context.ParentTable.Add(parent);
            await _context.SaveChangesAsync();
            return parent;
        }

        public async Task<Parent> ParentLogin(string email, string password)
        {
            var parent = await _context.ParentTable.FirstOrDefaultAsync(p => p.Email == email);
            if (parent == null)
            {
                throw new UnauthorizedAccessException("Invalid email or password.");
            }
            var hash = _parentHasher.VerifyHashedPassword(parent, parent.Password, password);
            if (hash != PasswordVerificationResult.Success)
            {
                throw new UnauthorizedAccessException("Invalid email or password.");
            }
            return parent;
        }

        public async Task<Child> ChildLogin(string parentEmail, string pin)
        {
            var child = await _context.ChildTable.FirstOrDefaultAsync(c => c.Parent.Email == parentEmail && c.PIN == pin);
            if (child == null)
            {
                throw new UnauthorizedAccessException("Invalid parent email or PIN.");
            }
            return child;
        }
    }
}
