using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Extensions;
using OjtMonitoringSystem.Models;

namespace OjtMonitoringSystem
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            // Database:Provider = "Sqlite" (default, zero setup) or "SqlServer" (Azure SQL / LocalDB / hosted)
            var provider = builder.Configuration["Database:Provider"] ?? "Sqlite";
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
            {
                if (provider == "SqlServer")
                    options.UseSqlServer(connectionString);
                else
                    options.UseSqlite(connectionString ?? "Data Source=ojt.db");
            });

            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = AppLimits.MaxFailedLoginAttempts;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(AppLimits.LockoutMinutes);
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            builder.Services.AddFeatureServices();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            // Create the schema straight from the entity classes (no migrations for this 2-day project),
            // then seed roles and the Coordinator account.
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await db.Database.EnsureCreatedAsync();
                await IdentitySeeder.SeedAsync(scope.ServiceProvider);
            }

            app.Run();
        }
    }
}
