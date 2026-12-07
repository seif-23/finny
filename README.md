# Finny

Finny is an ASP.NET Core MVC application for family tasks, Finnies, goals, rewards, and child savings jars.

## Project Structure

```text
FinnyApp.slnx
src/
  FinnyApp.Web/       Controllers, view models, Razor views, and static files
  FinnyApp.BLL/       Application interfaces and services
  FinnyApp.DAL/       Entities, EF Core context, repositories, and migrations
tests/
  FinnyApp.Tests/     SQL Server LocalDB integration tests
```

The application dependencies follow `Web -> BLL -> DAL`. Controllers call business services; services use the DAL context and repositories.

## Implemented Features

- Parent registration and parent/child cookie login. Passwords and child PINs are hashed.
- Parent child management, task assignment, task updates, and approvals.
- Children can view tasks and submit them for approval. Approving a task adds Finnies to the child's balance and four jars.
- Parent-created goals count approved tasks. Parents can create rewards, and children can redeem them using Finnies.
- Children can transfer Finnies between jars and use a simulated investment sandbox. Sandbox assets and prices are sample data and are not real investments.
- Parent and child pages require the matching authentication role. Form submissions use anti-forgery validation.

## Database Setup

Set `ConnectionStrings:DefaultConnection` in `src/FinnyApp.Web/appsettings.json` to a SQL Server connection available on your machine. The application applies pending migrations at startup. The configured database must be reachable before starting the web project.

## Run the Application

From the repository root:

```powershell
dotnet restore FinnyApp.slnx
dotnet build FinnyApp.slnx
dotnet run --project src/FinnyApp.Web
```

Open the local address printed by `dotnet run`, create a parent account, then add a child from the parent dashboard.

## Run Tests

The integration tests use SQL Server LocalDB:

```powershell
dotnet test FinnyApp.slnx
```
