using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.BLL.Interfaces;

public interface IAuthService
{
    Task<ServiceResult<Parent>> RegisterParentAsync(string name, string email, string password);
    Task<Parent?> AuthenticateParentAsync(string email, string password);
    Task<Child?> AuthenticateChildAsync(string parentEmail, string pin);
    Task<Parent> ParentJoin(string name, string email, string password);
    Task<Parent> ParentLogin(string email, string password);
    Task<Child> ChildLogin(string parentEmail, string pin);
}
