using System;
using System.Collections.Generic;
using System.Text;
using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.BLL.Interfaces
{
    public interface IAuthService
    {
        Task<Parent> ParentJoin(string name, string email, string password);
        Task<Parent> ParentLogin(string email, string password);
        Task<Child> ChildLogin(string parentEmail, string pin);
    }
}
