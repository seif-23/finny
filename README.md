# Finny — Family Tasks, Goals & Finnies Allowance App

Finny is an ASP.NET Core MVC web application designed to help parents teach children responsibility and financial literacy through chores (tasks), virtual rewards (**Finnies**), and family goals.

## Technology Stack

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core MVC
- **ORM & Database:** Entity Framework Core 10.0.14 with SQL Server (`DContext`)
- **Authentication:** ASP.NET Core Cookie Authentication (dual schemes: `FinnyParentCookie` and `FinnyChildCookie`)
- **Security:** `IPasswordHasher<Parent>` & `IPasswordHasher<Child>` (PBKDF2 password & PIN hashing), global `AutoValidateAntiforgeryTokenAttribute`
- **Testing:** xUnit (`FinnyApp.Tests`) with SQL Server LocalDB integration tests

## Architecture

The solution is organized as three application tiers with a one-way project reference flow:

```text
FinnyApp.Web (HTTP endpoints, authentication, presentation models and Razor Views)
      │
      ▼
FinnyApp.BLL (application and business services)
      │
      ▼
FinnyApp.DAL (entities, EF Core context, configurations and migrations)
```

`Program.cs` is the composition root: it configures the database and dependency injection. Web controllers depend on service interfaces from `FinnyApp.BLL.Services.Interfaces`, and each interface is registered with its implementation. HTTP-specific services such as `ICurrentUserService` live in the Web tier; business services use the DAL project for persistence. Keep controller actions focused on request validation, calling business services and selecting a response.

### Core Domain Entities (`FinnyApp.DAL`)

- `Parent` — Family administrator account (`ID`, `Name`, `Email` [unique], `Password` [hashed])
- `Child` — Child profile (`ID`, `ParentID`, `Name`, `PIN` [hashed 4-digit], `Finnies`)
- `Tasks` — Parent-created task (`ID`, `ParentID`, `Title`, `Description`, `RewardAmount`)
- `ChildTaskProgress` — Task assignment & workflow state (`Assigned`, `Done`, `Approved`, `Rejected`, `CompletedAt`, `ReviewedAt`)
- `FinniesTransaction` — Ledger of Finnies awarded to a child (`ID`, `ChildID`, `TaskID`, `Amount`, `Description`, `CreatedAt`)
- `Goal` / `ChildGoalProgress` — Family goals and child progress tracking
- `Reward` / `ChildRewardSelection` — Reward catalog and child selections

## Project Folder Structure

```text
FinnyApp/
├── FinnyApp.slnx
├── README.md
├── src/
│   ├── FinnyApp.DAL/
│   │   ├── Database/
│   │   │   ├── Configurations/
│   │   │   └── Migrations/
│   │   └── Entities/
│   ├── FinnyApp.BLL/
│   │   ├── Models/
│   │   └── Services/
│   │       └── Interfaces/
│   └── FinnyApp.Web/
│       ├── Controllers/Pages/
│       ├── Models/ModelViews/
│       ├── Services/
│       ├── Views/
│       ├── wwwroot/
│       └── Program.cs
└── tests/
    └── FinnyApp.Tests/
```

## Database Configuration & Migrations

The default connection string in `src/FinnyApp.Web/appsettings.json` targets SQL Server LocalDB:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=FinnyAppDb;Trusted_Connection=True;MultipleActiveResultSets=true"
}
```

Apply migrations from the `finny-final` root:

```powershell
dotnet ef database update --project src/FinnyApp.DAL --startup-project src/FinnyApp.Web
```

## How to Run

1. Ensure SQL Server LocalDB (or another SQL Server instance configured in `appsettings.json`) is running and migrations are applied.
2. Restore, build, and run:

```powershell
dotnet restore FinnyApp.slnx
dotnet build FinnyApp.slnx
dotnet run --project src/FinnyApp.Web
```

3. Run automated integration tests (requires SQL Server LocalDB):

```powershell
dotnet test FinnyApp.slnx
```

## Authentication Flow & Roles

- **Parent (`FinnyParentCookie`, Role: `Parent`):**
  - Registers via `/Join` (`GlobalController.Join`) with unique email and hashed password.
  - Logs in via `/Login` (`GlobalController.Login`).
  - Accesses `/Admin`, `/Admin/Tasking`, `/Admin/Goaling` (`ParentController`).
- **Child (`FinnyChildCookie`, Role: `Child`):**
  - Created by an authenticated parent on `/Admin` with a 4-digit PIN (stored hashed).
  - Logs in via `/ChildLogin` (`GlobalController.ChildLogin`) using **Parent Email + 4-digit PIN**.
  - PIN verification is strictly scoped to children belonging to that parent's family, and the issued cookie carries the child's exact `ClaimTypes.NameIdentifier` (`Child.ID`) and `ParentID`.
  - Accesses `/Me`, `/Me/Task`, `/Me/Goal` (`ChildController`).
- **Logout:** `POST /Logout` signs out both cookie schemes with anti-forgery protection.

## Implemented Features

- **Sprint 0:** Parent registration & Cookie Auth, Child family-scoped PIN Cookie Auth, PBKDF2 password & PIN hashing, server-side & client-side validation, global anti-forgery protection, layered `Web -> BLL -> DAL` project dependencies.
- **Sprint 1:** Parent task creation/editing/deletion/assignment with `RewardAmount`, parent ownership isolation, Child `My Tasks` page with `Mark as done`, Parent `Approval Inbox` with Approve/Reject, `Finnies` balance crediting, `FinniesTransaction` ledger.

## Known Limitations & Remaining Work

- **Goals & Rewards Progress:** Parents can create goals and children can view family goals, while automatic `ChildGoalProgress` incrementation and `Reward` redemption (`ChildRewardSelection`) remain for upcoming sprint work.
- **Arabic / RTL Localization:** The layout supports `dir` attribute switching, and form validation messages are currently standardized in English; full Arabic `.resx` localization and RTL stylesheet mirroring can be layered on top.
