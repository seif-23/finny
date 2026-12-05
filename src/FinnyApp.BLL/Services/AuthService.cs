using FinnyApp.BLL.Interfaces;
using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Database.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.BLL.Services;

public class AuthService : IAuthService
{
    private readonly DataContext _context;
    private readonly IPasswordHasher<Parent> _parentHasher;
    private readonly IPasswordHasher<Child> _childHasher;

    public AuthService(DataContext context, IPasswordHasher<Parent> parentHasher, IPasswordHasher<Child>? childHasher = null)
    {
        _context = context;
        _parentHasher = parentHasher;
        _childHasher = childHasher ?? new PasswordHasher<Child>();
    }

    public async Task<ServiceResult<Parent>> RegisterParentAsync(string name, string email, string password)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (await _context.ParentTable.AnyAsync(parent => parent.Email.ToLower() == normalizedEmail))
            return ServiceResult<Parent>.Failure("An account with this email already exists.");

        var parent = new Parent { Name = name.Trim(), Email = normalizedEmail, Password = string.Empty };
        parent.Password = _parentHasher.HashPassword(parent, password);
        _context.ParentTable.Add(parent);
        await _context.SaveChangesAsync();
        return ServiceResult<Parent>.Success(parent);
    }

    public async Task<Parent?> AuthenticateParentAsync(string email, string password)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var parent = await _context.ParentTable.FirstOrDefaultAsync(account => account.Email.ToLower() == normalizedEmail);
        if (parent == null) return null;
        var result = _parentHasher.VerifyHashedPassword(parent, parent.Password, password);
        return result == PasswordVerificationResult.Failed ? null : parent;
    }

    public async Task<Child?> AuthenticateChildAsync(string parentEmail, string pin)
    {
        var normalizedEmail = parentEmail.Trim().ToLowerInvariant();
        var children = await _context.ChildTable.Include(child => child.Parent)
            .Where(child => child.Parent.Email.ToLower() == normalizedEmail).ToListAsync();
        foreach (var child in children)
        {
            if (_childHasher.VerifyHashedPassword(child, child.PIN, pin) != PasswordVerificationResult.Failed)
                return child;
        }
        return null;
    }

    public async Task<Parent> ParentJoin(string name, string email, string password)
    {
        var result = await RegisterParentAsync(name, email, password);
        if (!result.Succeeded) throw new InvalidOperationException(result.Error);
        return result.Data!;
    }

    public async Task<Parent> ParentLogin(string email, string password)
    {
        return await AuthenticateParentAsync(email, password)
            ?? throw new UnauthorizedAccessException("Invalid email or password.");
    }

    public async Task<Child> ChildLogin(string parentEmail, string pin)
    {
        return await AuthenticateChildAsync(parentEmail, pin)
            ?? throw new UnauthorizedAccessException("Invalid parent email or PIN.");
    }
}
