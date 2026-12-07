# Finny — Comprehensive QA & Testing Audit Report

**Audit Date:** 2026-11-25  
**Target Solution:** `FinnyApp.slnx` (.NET 10, ASP.NET Core MVC, EF Core 10.0.14, SQL Server)  
**Audit Scope:** Read-only code, architecture, security, build/test, database, and isolated runtime/HTTP/concurrency verification (no application source files or migrations were modified).

---

## A. Executive Summary

Finny implements a clean `Web -> BLL -> DAL` three-layer architecture with working dual-cookie authentication (`FinnyParentCookie` / `FinnyChildCookie`), PBKDF2 password/PIN hashing, global anti-forgery protection, parent/child ownership isolation, and sequential task-to-Finnies approval/rejection workflows.

However, the audit identified **critical and high-severity blockers** that prevent the project from being productaion-ready:

1. **Critical — Race Condition / Duplicate Reward & Balance Drift (`ApproveTaskAsync`):** Concurrent approval requests for the same `Done` task both succeed, inserting **2 duplicate `FinniesTransaction` ledger rows** while `Child.Finnies` suffers a lost update (verified empirically: 2 transactions of 50 Finnies created = 100 in ledger, `Child.Finnies` = 50).
2. **Critical — Solution Restore/Build/Test Failure (`NU1605`):** `FinnyApp.BLL.csproj` erroneously references `Microsoft.NET.Test.Sdk` (`18.12.0`), causing `dotnet restore FinnyApp.slnx` and `dotnet test FinnyApp.slnx` to **FAIL** with `NU1605` package downgrade error against `FinnyApp.Tests.csproj` (`17.14.1`).
3. **High — Target Database Schema Drift (`FinnyDB`):** The configured database in `appsettings.json` (`(local)\SQLEXPRESS` → `FinnyDB`) only has `FirstShot` applied and is missing `AddSprint0And1Consolidation` (`FinniesTransactionTable`, `TaskProgressStatus` `int` column, `IX_ParentTable_Email`).
4. **High — Child PIN Collision / Missing Child Name Lookup:** `ChildLogin` only accepts `ParentEmail` + `PIN` (no child name), and `CreateChildAsync` does not enforce unique PINs per family. If two children in the same family share a PIN, `AuthenticateChildAsync` always logs into the first child and the second child can never log in (verified empirically).
5. **Medium — Arabic RTL & Localization Not Implemented:** `<html lang="en" dir="ltr">` is hardcoded in `_Layout.cshtml`; no Arabic translation, RTL mirroring, or language switcher exists.
6. **Blocked — Browser UI E2E:** Real browser automation via Chrome DevTools MCP was **BLOCKED** (`DevToolsActivePort` not available), though full live **HTTP-level** E2E verification was executed against `FinnyApp.Web.exe` with an isolated disposable LocalDB database.

---

## B. Architecture Verification (`Web -> BLL -> DAL`)

| Layer | Project | Compliance | Findings |
|---|---|---|---|
| **Web** | `FinnyApp.Web` | **PASS** | `GlobalController`, `ParentController`, and `ChildController` have zero direct `DContext` references; all persistence and business logic are delegated to `AuthService`, `ParentService`, and `ChildService`. Minor note: `ChildController.Me()` computes task status counts in-controller via LINQ. |
| **BLL** | `FinnyApp.BLL` | **FAIL (Dependencies)** | Business logic is properly encapsulated in `AuthService`, `ParentService`, `ChildService`, and `ServiceResult`. However, `FinnyApp.BLL.csproj` includes misplaced/unnecessary packages: `Microsoft.NET.Test.Sdk` (`18.12.0`), `Microsoft.AspNetCore.Authentication.Cookies` (`2.3.0`), `Microsoft.Extensions.Identity.Core` (`10.0.0`), `Microsoft.EntityFrameworkCore.Design`, and `Microsoft.EntityFrameworkCore.Tools`. |
| **DAL** | `FinnyApp.DAL` | **PASS** | `DContext`, entities, `IEntityTypeConfiguration<T>` classes, and EF Core migrations are cleanly isolated in `FinnyApp.DAL`. |

---

## C. Sprint 0 Results

| ID | Feature | Status | Evidence & Notes |
|---|---|---|---|
| **S0-1** | **Cookie Authentication** | **PASS** *(with minor notes)* | Dual schemes `FinnyParentCookie` (7d, `LoginPath=/Login`) and `FinnyChildCookie` (1d, `LoginPath=/ChildLogin`) with `HttpOnly=true`, `SameSite=Lax`. Verified via live HTTP tests: anonymous `/Admin` → `302 /Login`, anonymous `/Me` → `302 /ChildLogin`, Parent→`/Me` → `302 /ChildLogin`, Child→`/Admin` → `302 /Login`, `POST /Join` without CSRF token → `400`, `POST /Logout` signs out both schemes. *Notes:* No `CurrentUser` service exists (claims read directly in `ParentController.GetParentId()` / `ChildController.GetChildId()`, which throw `InvalidOperationException` if claim is missing). |
| **S0-2** | **Hashing & Validation** | **PASS** *(with minor gaps)* | `IPasswordHasher<Parent>` and `IPasswordHasher<Child>` (PBKDF2) hash passwords and 4-digit PINs; no plaintext storage. Unique index on `ParentTable.Email`. ViewModels use `[Required]`, `[EmailAddress]`, `[StringLength]`, `[RegularExpression(@"^\d{4}$")]`. *Gaps:* `CreateTask`/`UpdateTask` redirect with generic `TempData["ErrorMessage"]` on invalid `ModelState` instead of field-level errors; `Admin.cshtml` task form lacks `asp-validation-for` spans; `ParentService` does not check for null/whitespace `title`/`description` if called directly. |
| **S0-3** | **Cleanup** | **PASS** *(with minor notes)* | No hardcoded parent emails, hardcoded parent IDs, or credential seed data in `DContext.OnModelCreating` or `Program.cs`. `Error.cshtml` and `/Error` route exist. *Notes:* Workspace is not a Git repository (`.git` missing); `FinnyApp.Web.csproj.user` and `bin/`/`obj/` exist on disk; `README.md` documents LocalDB `FinnyAppDb` while `appsettings.json` uses `(local)\SQLEXPRESS` `FinnyDB`. |
| **S0-4** | **Child PIN Login** | **FAIL** *(Design Flaw)* | `GlobalController.ChildLogin`, `ChildLoginViewModel`, `ChildLogin.cshtml`, and `AuthService.AuthenticateChildAsync` exist and scope lookup by `Parent.ID`. **Missing/Broken:** No child name lookup/input exists, and `CreateChildAsync` does not enforce unique PINs per family. Empirically verified: when two children under the same parent share PIN `1234`, `AuthenticateChildAsync` always authenticates `ChildA` (ID 1) and `ChildB` (ID 2) can never log in. |
| **S0-5** | **Design System & RTL** | **FAIL** *(RTL/i18n Missing)* | `_Layout.cshtml`, `site.css`, `site.js`, brand palette, buttons, `.notice`/`.field-error` alerts, validation styles, and responsive breakpoints (`980px`, `820px`, `480px`) are implemented. **Missing:** `<html lang="en" dir="ltr">` is hardcoded; no Arabic RTL, no language switching, no `.resx` localization, physical CSS properties (`margin-left`, `padding-right`, `right`) used instead of logical properties, and no toast component. |

---

## D. Sprint 1 Results

| ID | Feature | Status | Evidence & Notes |
|---|---|---|---|
| **S1-1** | **Task Assignment** | **PARTIAL** | `TaskProgressStatus` enum (`Assigned=0, Done=1, Approved=2, Rejected=3`), `ChildTaskProgress` entity, and migration exist. Child visibility is isolated (`ChildID == childId`). Invalid state transitions are blocked. *Gaps:* `CreateTaskAsync` only assigns to a single `childId` (not multiple children); assigning another child via `UpdateTaskAsync` creates duplicate task cards in `Tasking.cshtml`; no unique index on `(TaskID, ChildID)`. |
| **S1-2** | **Parent Tasks Management** | **PASS** *(with minor UX gaps)* | Create, Edit, Delete, Assign, `RewardAmount`, parent ownership (`ParentID == parentId`), child ownership (`c.ParentID == parentId`), and `rewardAmount < 0` validation all work. *Gap:* Invalid `ModelState` on `CreateTask`/`UpdateTask` redirects with generic TempData error. |
| **S1-3** | **Child My Tasks** | **PASS** | `ChildController.Task`, `Views/Child/Task.cshtml`, `CompleteTask` POST, and `ChildService.MarkTaskDoneAsync` exist and passed live HTTP E2E tests. Cross-child completion is blocked. |
| **S1-4** | **Parent Approval Inbox** | **PASS** *(excluding RTL)* | Approval Inbox is rendered in both `Admin.cshtml` and `Tasking.cshtml` with pending tasks, child name, `RewardAmount`, Approve/Reject actions, and child Finnies balance on `Admin.cshtml`. Arabic RTL is not implemented (see S0-5). |
| **S1-5** | **Approve/Reject & Finnies Ledger** | **FAIL** *(Critical Concurrency Bug)* | Sequential approval/rejection passed (1 reward credited on Approve, re-approval blocked, 0 credited on Reject, invalid status & cross-parent blocked). **CRITICAL FAIL:** Concurrent `ApproveTaskAsync` calls on the same `Done` task both succeed (`R1=True, R2=True`), creating **2 `FinniesTransaction` rows** (100 Finnies total in ledger) while `Child.Finnies` only becomes **50** (lost update). Also `FinniesTransaction` lacks a `Type` column and `ProgressID`/unique constraint. |

---

## E. Security Findings

| Severity | File | Class / Method | Issue | Reproduction / Impact | Recommended Remediation |
|---|---|---|---|---|---|
| **Critical** | `src/FinnyApp.BLL/Services/ParentService.cs` | `ParentService.ApproveTaskAsync` | **Race condition / TOCTOU allowing duplicate reward transactions and balance drift.** No DB transaction, no optimistic concurrency token, no atomic conditional update. | Two concurrent POSTs to `/Parent/ApproveTask` for the same `progressId` both pass `progress.Status != TaskProgressStatus.Done`, insert 2 `FinniesTransaction` records, and overwrite `Child.Finnies` (lost update). | Wrap in `BeginTransactionAsync` (or atomic `ExecuteUpdateAsync` where `Status == Done` checking `rowsAffected == 1`), add `[Timestamp]` `RowVersion` on `ChildTaskProgress` and `Child`, and add a unique constraint on `FinniesTransaction` per `ProgressID`. |
| **High** | `src/FinnyApp.BLL/Services/AuthService.cs`, `ParentService.cs` | `AuthenticateChildAsync`, `CreateChildAsync` | **Family-wide PIN collision locks out second child.** No child name on login and no unique PIN check per parent. | Parent creates `ChildA` and `ChildB` with PIN `1234`. `AuthenticateChildAsync` always returns `ChildA`; `ChildB` can never authenticate. | Either add `ChildName` (or child selector) to `ChildLoginViewModel` + `AuthenticateChildAsync`, or enforce unique PINs per `ParentID` in `CreateChildAsync`. |
| **Medium** | `src/FinnyApp.Web/Controllers/Pages/ParentController.cs`, `ChildController.cs` | `GetParentId()`, `GetChildId()` | **Unhandled `InvalidOperationException` (HTTP 500) on missing/malformed `NameIdentifier` claim.** | If an authenticated cookie lacks a numeric `NameIdentifier` claim, accessing `/Admin` or `/Me` throws an unhandled exception instead of signing out/challenging. | Return `Challenge()` or `Forbid()` (or sign out and redirect) if `TryParse` fails. |
| **Medium** | `src/FinnyApp.Web/Program.cs` | Cookie & HTTPS config | **`CookieSecurePolicy.SameAsRequest`** allows cookies over plain HTTP if deployed without TLS termination. | Session cookies can be transmitted over unencrypted HTTP when accessed via `http://`. | Use `CookieSecurePolicy.Always` in non-Development environments. |
| **Low** | `src/FinnyApp.Web/Controllers/Pages/ParentController.cs` | `CreateTask`, `UpdateTask`, `CreateGoal` | **Generic error redirect loses field validation feedback;** `ParentService` relies solely on ViewModel DataAnnotations for non-empty `title`/`description`. | Calling `ParentService.CreateTaskAsync` directly with whitespace strings succeeds with empty titles/descriptions. | Validate `string.IsNullOrWhiteSpace` in `ParentService` and return `View` with `ModelState` errors where appropriate. |

---

## F. Database Findings

1. **Model vs. Snapshot (`DContext` vs `DContextModelSnapshot`):** **PASS** — `WorkflowTests.ModelSnapshot_HasNoPendingModelChanges` passed; no pending model changes in code.
2. **Actual Local Database (`(local)\SQLEXPRESS` → `FinnyDB`):** **FAIL (Schema Drift)** — Read-only inspection of `__EFMigrationsHistory` and `INFORMATION_SCHEMA.TABLES` showed **only `20261107214336_FirstShot`** is applied:
   - `FinniesTransactionTable` does **not** exist in `FinnyDB`.
   - `AddSprint0And1Consolidation` (`20261125160000`) has **not** been applied.
   - Running `FinnyApp.Web` with the current `appsettings.json` connection string will fail on any query touching `FinniesTransactionTable`, `CompletedAt`, `ReviewedAt`, or `TaskProgressStatus` (`int` vs `bit`).
3. **Model & Constraint Gaps:**
   - `ChildTaskProgress` has no unique index on `(TaskID, ChildID)`.
   - `ChildTaskProgress` and `Child` have no `rowversion` / `[Timestamp]` concurrency token.
   - `FinniesTransaction` has no `Type` column (e.g., `Earned` vs `Redeemed`) and no `ProgressID` FK/unique index.
   - `Goal`, `Reward`, `ChildGoalProgress`, and `ChildRewardSelection` have no `IEntityTypeConfiguration<T>` classes (`Goal.Title` and `Reward.Title` default to `nvarchar(max)`).

---

## G. Automated Test Results

| Command | Exit Code | Result | Details |
|---|---|---|---|
| `dotnet restore FinnyApp.slnx` | `1` | **FAIL** | `FinnyApp.Tests.csproj : error NU1605: Warning As Error: Detected package downgrade: Microsoft.NET.Test.Sdk from 18.12.0 to 17.14.1` (due to `FinnyApp.BLL.csproj` referencing `Microsoft.NET.Test.Sdk` `18.12.0`). 2 `NU1510` warnings in `FinnyApp.BLL.csproj`. |
| `dotnet build FinnyApp.slnx --no-restore` | `1` | **FAIL** | `FinnyApp.BLL.csproj`: 2 `NU1510` warnings. `FinnyApp.Web.csproj`: `MSB3027`/`MSB3021` (2 errors) because an orphaned `FinnyApp.Web.exe` (PID `3028`) locked `FinnyApp.BLL.dll`. `FinnyApp.Tests.csproj`: `NU1605` (1 error). |
| `dotnet test FinnyApp.slnx --no-restore --verbosity normal` | `1` | **FAIL** | Build failed (`NU1605` on `FinnyApp.Tests.csproj` / `NU1510` on `FinnyApp.BLL.csproj`). |
| `dotnet vstest tests\FinnyApp.Tests\bin\Debug\net10.0\FinnyApp.Tests.dll` | `0` | **PASS** *(pre-built binary)* | **Discovered:** 2, **Passed:** 2, **Failed:** 0, **Skipped:** 0 (Duration: 5s against `(localdb)\mssqllocaldb`). |

**Existing Test Coverage Assessment:** `WorkflowTests.cs` meaningfully tests EF Core migrations (`ModelSnapshot_HasNoPendingModelChanges`) and BLL happy paths + basic ownership isolation (`EndToEnd_Auth_Task_Approval_And_Finnies_Ledger`), but **does not** test Controllers/HTTP/CSRF/cookies, rejection workflow, concurrency, or duplicate-PIN collisions.

---

## H. End-to-End Results

1. **Browser UI E2E (Chrome DevTools):** **BLOCKED** — `chrome_devtools` MCP could not connect (`DevToolsActivePort` missing).
2. **Live HTTP E2E (against `FinnyApp.Web.exe` on `http://127.0.0.1:5099` + disposable `FinnyAuditE2E` LocalDB):** **PASS** (all sequential scenarios verified via HTTP requests, cookies, CSRF tokens, HTML responses, and DB state):
   - Anonymous `/Admin` → `302 /Login`; Anonymous `/Me` → `302 /ChildLogin`; `POST /Join` without CSRF token → `400`.
   - Parent registration (`/Join`) → `302 /Admin`; Parent accessing `/Me` → `302 /ChildLogin`.
   - Created `ChildA` (`1111`) and `ChildB` (`2222`).
   - Created `Clean Room` (25 Finnies) and `Wash Dishes` (15 Finnies) assigned to `ChildA`.
   - Parent `/Logout` → subsequent `/Admin` → `302 /Login`.
   - `ChildA` login (`/ChildLogin`) → `302 /Me`; `ChildA` accessing `/Admin` → `302 /Login`.
   - `ChildA` viewed both tasks on `/Me/Task` and marked both `Done`.
   - Parent logged in, approved `Clean Room` and rejected `Wash Dishes`.
   - `ChildA` `/Me` displayed `25 Finnies`; DB verified `ChildA.Finnies = 25` and `FinniesTransactionTable` had `1` row of `25`.
   - `ChildB` logged in; `/Me/Task` did not contain `Clean Room` or `Wash Dishes`.
3. **Isolated BLL & Concurrency Tests (`AuditRunner` against disposable LocalDB):**
   - **PASS:** Rejection flow (`Finnies=0, TxCount=0`), resubmit after rejection (`Done`), invalid status approval/rejection blocked, cross-child `MarkTaskDoneAsync` blocked, cross-parent `ApproveTaskAsync`/`RejectTaskAsync` blocked.
   - **FAIL:** Concurrent `ApproveTaskAsync` (2 simultaneous threads) → `R1=True, R2=True, ChildB_Finnies=50, TxCount=2` (duplicate reward + balance drift).
   - **FAIL:** Same-PIN children in same family → `AuthenticateChildAsync` always returns `ChildA` (ID 1).

---

## I. Missing Implementations

1. **Goals Progress & Reward Redemption (Sprint 2):** `Goal` / `ChildGoalProgress` incrementation on task approval and `Reward` / `ChildRewardSelection` UI and services are not implemented (`RewardController`/views do not exist).
2. **Arabic RTL & Localization (S0-5):** No `.resx` resources, no `ar` culture / `dir="rtl"` switching, no RTL-mirrored CSS.
3. **Child Name on Child Login (S0-4):** Only `ParentEmail` and `PIN` exist; no child name lookup/disambiguation.
4. **Multi-Child Task Assignment (S1-1):** `CreateTaskAsync` only accepts a single `ChildId`.
5. **CurrentUser Service (S0-1):** Claims are parsed directly in controllers instead of a shared `ICurrentUserService`.
6. **FinniesTransaction `Type` Field (S1-5):** Ledger entity only tracks `Amount` and `Description`, with no transaction type enum/column.

---

## J. Prioritized Action Plan

- **P0 (Critical Security & Data Integrity):**
  1. Fix `ApproveTaskAsync` race condition using a DB transaction + atomic conditional update (`WHERE Status = Done`) / `RowVersion` concurrency token + unique ledger constraint.
  2. Remove `Microsoft.NET.Test.Sdk` (and `Microsoft.AspNetCore.Authentication.Cookies`, `EntityFrameworkCore.Design`/`.Tools`) from `FinnyApp.BLL.csproj` so `dotnet restore` and `dotnet test` succeed.
  3. Apply `AddSprint0And1Consolidation` migration to `FinnyDB` (or align `appsettings.json` with the target DB).
- **P1 (Core Functionality Blockers):**
  4. Resolve Child PIN collision by adding child name to `ChildLogin` or enforcing unique PINs per family in `CreateChildAsync`.
  5. Stop orphaned `FinnyApp.Web.exe` (PID 3028) locking `FinnyApp.BLL.dll` during builds.
  6. Add automated tests in `FinnyApp.Tests` for rejection, concurrency, duplicate PINs, and controller/HTTP/CSRF/cookie behavior.
- **P2 (UI & Workflow Improvements):**
  7. Implement Arabic RTL (`dir="rtl"`, logical CSS properties, `.resx` localization, language switcher).
  8. Preserve field-level validation errors on `CreateTask`/`UpdateTask` and support multi-child task assignment without duplicate task cards.
  9. Add `GetParentId`/`GetChildId` graceful auth challenge fallback instead of throwing `InvalidOperationException`.
- **P3 (Cleanup & Documentation):**
  10. Initialize Git tracking (or clean untracked `bin/`, `obj/`, `.csproj.user`), align `README.md` connection string docs with `appsettings.json`, and add `IEntityTypeConfiguration<T>` for `Goal`/`Reward` entities.

---

## K. Files Inspected

- **Root & Solution:** `README.md`, `INTEGRATION_REPORT.md`, `FinnyApp.slnx`
- **DAL:** `FinnyApp.DAL.csproj`, `DContext.cs`, `Parent.cs`, `Child.cs`, `Tasks.cs`, `ChildTaskProgress.cs`, `FinniesTransaction.cs`, `TaskProgressStatus.cs`, `Goal.cs`, `Reward.cs`, `ChildGoalProgress.cs`, `ChildRewardSelection.cs`, `ParentConfiguration.cs`, `ChildConfiguration.cs`, `TasksConfiguration.cs`, `FinniesTransactionConfiguration.cs`, `20261107214336_FirstShot.cs`, `20261125160000_AddSprint0And1Consolidation.cs`
- **BLL:** `FinnyApp.BLL.csproj`, `ServiceResult.cs`, `AuthService.cs`, `ParentService.cs`, `ChildService.cs`
- **Web:** `FinnyApp.Web.csproj`, `Program.cs`, `appsettings.json`, `appsettings.Development.json`, `launchSettings.json`, `GlobalController.cs`, `ParentController.cs`, `ChildController.cs`, all 8 ViewModels in `Models/ModelViews/`, all 14 Razor Views (`_Layout.cshtml`, `_ParentTabs.cshtml`, `_ChildTabs.cshtml`, `Global/*`, `Parent/*`, `Child/*`), `site.css`, `site.js`, `_Layout.cshtml.css`
- **Tests:** `FinnyApp.Tests.csproj`, `WorkflowTests.cs`

---

## L. Verification Limitations

1. **Browser UI E2E (`chrome_devtools`):** Blocked because Chrome remote debugging (`DevToolsActivePort`) was unavailable. Visual rendering, client-side jQuery validation, and responsive CSS layout were inspected in source but not executed in a live browser.
2. **Git History:** Directory is not a Git repository (`.git` absent), so commit/branch history could not be inspected.
3. **Production Database:** Only read-only metadata (`__EFMigrationsHistory`, `INFORMATION_SCHEMA.TABLES`) was inspected on `(local)\SQLEXPRESS` `FinnyDB`; no data was modified and no migrations were applied to `FinnyDB`.
