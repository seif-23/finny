using FinnyApp.BLL.Models;
using FinnyApp.DAL.Entities;

namespace FinnyApp.BLL.Services.Interfaces;

public interface IAuthService
{
    Task<ServiceResult<Parent>> RegisterParentAsync(string name, string email, string password);
    Task<Parent?> AuthenticateParentAsync(string email, string password);
    Task<Child?> AuthenticateChildAsync(string parentEmail, string pin);
}
