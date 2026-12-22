using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using NetIncident.Data;
using NetIncident.Services;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<RequestWorkflowService>();
builder.Services.AddScoped<AuditService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "NetIncident.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Events.OnValidatePrincipal = async context =>
        {
            string? idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idText, out int userId))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            AppDbContext db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            NetIncident.Models.User? account = await db.Users.Include(x => x.Role).FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive);
            if (account == null || account.Role == null)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            ClaimsIdentity? identity = context.Principal?.Identity as ClaimsIdentity;
            if (identity != null)
            {
                Claim? roleClaim = identity.FindFirst(ClaimTypes.Role);
                if (roleClaim?.Value != account.Role.Name)
                {
                    if (roleClaim != null) identity.RemoveClaim(roleClaim);
                    identity.AddClaim(new Claim(ClaimTypes.Role, account.Role.Name));
                    context.ShouldRenew = true;
                }
                Claim? nameClaim = identity.FindFirst(ClaimTypes.Name);
                if (nameClaim?.Value != account.Login)
                {
                    if (nameClaim != null) identity.RemoveClaim(nameClaim);
                    identity.AddClaim(new Claim(ClaimTypes.Name, account.Login));
                    context.ShouldRenew = true;
                }
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options => options.Cookie.SameSite = SameSiteMode.Strict);

WebApplication app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

await DbInitializer.InitializeAsync(app.Services, app.Environment.ContentRootPath,
    builder.Configuration.GetValue<bool>("Database:ApplySchemaOnStartup"));

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
