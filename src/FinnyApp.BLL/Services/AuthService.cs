using FinnyApp.BLL.Models;
using FinnyApp.BLL.Services.Interfaces;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services
{
    public class AuthService : IAuthService
    {
        private readonly DContext _context;
        private readonly IPasswordHasher<Parent> _parentHasher;
        private readonly IPasswordHasher<Child> _childHasher;

        public AuthService(
            DContext context,
            IPasswordHasher<Parent> parentHasher,
            IPasswordHasher<Child> childHasher)
        {
            _context = context;
            _parentHasher = parentHasher;
            _childHasher = childHasher;
        }

        public async Task<ServiceResult<Parent>> RegisterParentAsync(string name, string email, string password)
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();
            var trimmedName = name.Trim();

            var exists = await _context.ParentTable
                .AnyAsync(p => p.Email.ToLower() == normalizedEmail);

            if (exists)
            {
                return ServiceResult<Parent>.Fail("This email is already registered.");
            }

            var parent = new Parent
            {
                Name = trimmedName,
                Email = normalizedEmail,
                Password = string.Empty
            };

            parent.Password = _parentHasher.HashPassword(parent, password);

            _context.ParentTable.Add(parent);
            await _context.SaveChangesAsync();

            return ServiceResult<Parent>.Success(parent);
        }

        public async Task<Parent?> AuthenticateParentAsync(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            {
                return null;
            }

            var normalizedEmail = email.Trim().ToLowerInvariant();
            var parent = await _context.ParentTable
                .FirstOrDefaultAsync(p => p.Email.ToLower() == normalizedEmail);

            if (parent == null)
            {
                return null;
            }

            var verification = _parentHasher.VerifyHashedPassword(parent, parent.Password, password);
            return verification != PasswordVerificationResult.Failed ? parent : null;
        }

        public async Task<Child?> AuthenticateChildAsync(string parentEmail, string pin)
        {
            if (string.IsNullOrWhiteSpace(parentEmail) || string.IsNullOrWhiteSpace(pin))
            {
                return null;
            }

            var normalizedEmail = parentEmail.Trim().ToLowerInvariant();
            var parent = await _context.ParentTable
                .FirstOrDefaultAsync(p => p.Email.ToLower() == normalizedEmail);

            if (parent == null)
            {
                return null;
            }

            var children = await _context.ChildTable
                .Where(c => c.ParentID == parent.ID)
                .ToListAsync();

            Child? matchingChild = null;

            foreach (var child in children)
            {
                var verification = _childHasher.VerifyHashedPassword(child, child.PIN, pin);
                if (verification == PasswordVerificationResult.Failed)
                {
                    continue;
                }

                if (matchingChild != null)
                {
                    return null;
                }

                matchingChild = child;
            }

            return matchingChild;
        }
    }
}
