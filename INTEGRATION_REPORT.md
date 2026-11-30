# Finny Consolidation & Integration Report

## 1. Base Architecture Decision

`finny-main` was used as the foundation, preserving the **old architecture**:
- Entities: `Parent`, `Child`, `Tasks`, `ChildTaskProgress`, `Goal`, `Reward`, `ChildGoalProgress`, `ChildRewardSelection`
- DbContext: `DContext`
- Three-layer structure: `FinnyApp.Web -> FinnyApp.BLL -> FinnyApp.DAL`

The alternative architecture (`User`, `SubUser`, `DataContext`, `Task`) from `finny-dal-cleaning-service-company` and `finny-s0-2-hashing-validation` was **not** adopted; instead, its authentication, hashing, and validation patterns were selectively adapted into the `Parent` / `Child` / `DContext` architecture.

---

## 2. What Was Integrated From Each Source Version

| Source Folder | Integrated / Adapted Features |
|---|---|
| `finny-main` | Base solution structure, `DContext`, all 8 domain entities, `FirstShot` migration, CSS design system (`site.css`, `site.js`), `_Layout.cshtml`, `_ParentTabs.cshtml`, `_ChildTabs.cshtml`, `Home.cshtml`. |
| `finny-feature-parent-tasks-management` | Parent task CRUD (`CreateTask`, `UpdateTask`, `DeleteTask`, `GetParentTasks`, `GetParentChildren`), `RewardAmount` support, `Tasking.cshtml` task management UI. |
| `finny-dal-cleaning-service-company` | Dual Cookie Authentication schemes (`FinnyParentCookie` and `FinnyChildCookie`), role-based `[Authorize]` attributes, login/logout flow, `ChildLogin` concept. |
| `finny-s0-2-hashing-validation` | `IPasswordHasher<T>` password hashing, EF Core `IEntityTypeConfiguration<T>` (`ParentConfiguration` with unique `Email` index & `MaxLength`), DataAnnotation validation attributes (`[Required]`, `[EmailAddress]`, `[StringLength]`, `[RegularExpression(@"^\d{4}$")]`). |

---

## 3. Conflicts Found & Resolved

1. **Incompatible Entity/DbContext Naming:**
   - *Conflict:* `finny-dal-cleaning-service-company` and `finny-s0-2-hashing-validation` renamed `Parent`/`Child`/`DContext`/`Tasks` to `User`/`SubUser`/`DataContext`/`Task` and introduced separate migrations (`20261123202136_FirstMig`).
   - *Resolution:* Kept `finny-main`'s `DContext` and `FirstShot` migration, and added a single consistent second migration (`20261125160000_AddSprint0And1Consolidation`) with `ParentConfiguration`, `ChildConfiguration`, `TasksConfiguration`, `FinniesTransactionConfiguration`, and `TaskProgressStatus` enum.
2. **Duplicate & Plaintext Seed Data:**
   - *Conflict:* `finny-feature-parent-tasks-management` seeded a hardcoded demo parent (`demo@finny.com` / `123456`) and child (`1234`) in **both** `DContext.OnModelCreating` (`HasData`) and `Program.cs`.
   - *Resolution:* Removed all hardcoded credentials and duplicate seed data from `DContext.OnModelCreating` and `Program.cs`.
3. **Shared `AdminViewModel` Validation Conflict:**
   - *Conflict:* `AdminViewModel` was reused across `CreateChild`, `CreateTask`, and `CreateGoal`, which would cause unrelated form fields to fail `ModelState.IsValid`.
   - *Resolution:* Split into dedicated ViewModels (`CreateChildViewModel`, `CreateTaskViewModel`, `EditTaskViewModel`, `CreateGoalViewModel`) composed inside `AdminViewModel`.
4. **Architectural Layer Violations:**
   - *Conflict:* `finny-dal-cleaning-service-company` and `finny-s0-2-hashing-validation` injected `DataContext` directly into `UserController` and `SubUserController`, leaving `AuthService` and `ParentService` commented out. `finny-feature-parent-tasks-management` injected `IHttpContextAccessor` into `ParentService` and relied on `Session`.
   - *Resolution:* Removed `IHttpContextAccessor` and `Session` from `ParentService`. Controllers now extract `parentId`/`childId` from authenticated Cookie claims and delegate all business logic and data access to `AuthService`, `ParentService`, and `ChildService`.

---

## 4. Security Issues Fixed

1. **Cross-Family Child PIN Authentication Bug (`finny-dal-cleaning-service-company`):**
   - *Issue:* `SubUserController` checked `UserTable.AnyAsync(u => u.Email == model.Email)` and `SubUserTable.AnyAsync(u => u.PIN == model.PIN)` independently, allowing a PIN from any family to log in under another parent's email, and hardcoded `ClaimTypes.Name = "SubUser"` instead of the child's ID.
   - *Fix:* `AuthService.AuthenticateChildAsync` looks up the `Parent` by normalized email, loads only children where `c.ParentID == parent.ID`, verifies the hashed PIN per child, and issues `ClaimTypes.NameIdentifier = child.ID.ToString()` and `"ParentID" = child.ParentID.ToString()`.
2. **Plaintext Passwords and PINs:**
   - *Fix:* `Parent.Password` and `Child.PIN` are hashed using `IPasswordHasher<Parent>` and `IPasswordHasher<Child>` before persistence and verified via `VerifyHashedPassword`.
3. **Hardcoded Parent Email in `ParentService` (`finny-main`):**
   - *Issue:* `finny-main` queried `n.Email == "dal@mail.com"`.
   - *Fix:* All `ParentService` methods require `int parentId` from authenticated claims and filter every query/mutation by `ParentID == parentId`.
4. **Task Editing Deleting Other Children's Progress (`finny-feature-parent-tasks-management`):**
   - *Issue:* `UpdateTask` removed `ChildTaskProgress` rows for other children.
   - *Fix:* `ParentService.UpdateTaskAsync` preserves existing progress records and only adds a new `ChildTaskProgress` if the selected child is not yet assigned.
5. **Missing Anti-Forgery & Cookie Hardening:**
   - *Fix:* Added global `AutoValidateAntiforgeryTokenAttribute`, `HttpOnly = true`, `SameSite = SameSiteMode.Lax`, and `POST /Logout`.

---

## 5. Build & Test Results

- **Solution Build:** `dotnet build FinnyApp.slnx` — **Succeeded (0 warnings, 0 errors)** on .NET SDK `10.0.401`.
- **Automated Integration Tests (`FinnyApp.Tests.WorkflowTests`):** `dotnet test FinnyApp.slnx` against SQL Server LocalDB (`MSSQLLocalDB`) — **Passed: 2, Failed: 0, Skipped: 0**:
  - `ModelSnapshot_HasNoPendingModelChanges`: Verified `DContext` matches `DContextModelSnapshot` with zero pending model changes after applying `FirstShot` and `AddSprint0And1Consolidation`.
  - `EndToEnd_Auth_Task_Approval_And_Finnies_Ledger`: Verified parent registration, duplicate email rejection, password hashing, parent login, child creation with 4-digit PIN hashing, family-scoped child PIN login, cross-family PIN rejection, task creation/assignment, parent ownership isolation, child task completion (`Done`), parent approval (`Approved`), `Child.Finnies` crediting, double-approval prevention, and `FinniesTransaction` ledger recording.

---

## 6. Manual Actions Required

1. Update `src/FinnyApp.Web/appsettings.json` (`DefaultConnection`) if deploying to a SQL Server instance other than `(localdb)\mssqllocaldb`.
2. Run `dotnet ef database update --project src/FinnyApp.DAL --startup-project src/FinnyApp.Web` to create/update the target database.
3. Implement `Goal` progress incrementation and `Reward` redemption workflows in Sprint 2.
