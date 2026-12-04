using FinnyApp.BLL.Services;
using FinnyApp.BLL.Services.Interfaces;
using FinnyApp.DAL.Repositories.Classes;
using FinnyApp.DAL.Repositories.Interfaces;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Entities;
using FinnyApp.Web;
using FinnyApp.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

builder.Services.AddControllersWithViews(options =>
    {
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    })
    .AddViewLocalization()
    .AddDataAnnotationsLocalization(options =>
    {
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource));
    });

builder.Services.AddDbContext<DContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IPasswordHasher<Parent>, PasswordHasher<Parent>>();
builder.Services.AddScoped<IPasswordHasher<Child>, PasswordHasher<Child>>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ParentService>();
builder.Services.AddScoped<ChildService>();
builder.Services.AddScoped<JarService>();
builder.Services.AddScoped<IJarService>(sp => sp.GetRequiredService<JarService>());
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<SandboxService>();
builder.Services.AddScoped<GamificationService>();
builder.Services.AddScoped<ParentDashboardService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHostedService<SandboxPriceBackgroundService>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = "FinnyParentCookie";
        options.DefaultChallengeScheme = "FinnyParentCookie";
    })
    .AddCookie("FinnyParentCookie", options =>
    {
        options.Cookie.Name = "FinnyParentCookie";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/Login";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    })
    .AddCookie("FinnyChildCookie", options =>
    {
        options.Cookie.Name = "FinnyChildCookie";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/ChildLogin";
        options.AccessDeniedPath = "/ChildLogin";
        options.ExpireTimeSpan = TimeSpan.FromDays(1);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<DContext>();
    context.Database.Migrate();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

var supportedCultures = new[] { "en", "ar" };
var localizationOptions = new RequestLocalizationOptions()
    .SetDefaultCulture("en")
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures);

app.UseHttpsRedirection();
app.UseRequestLocalization(localizationOptions);
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Global}/{action=Home}/{id?}")
    .WithStaticAssets();

app.Run();
