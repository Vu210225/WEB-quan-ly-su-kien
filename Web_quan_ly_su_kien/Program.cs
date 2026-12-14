using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Web_quan_ly_su_kien.Data;

namespace Web_quan_ly_su_kien
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var port = Environment.GetEnvironmentVariable("PORT");
            if (!string.IsNullOrEmpty(port))
            {
                builder.WebHost.UseUrls($"http://+:{port}");
            }

            var dbProvider = builder.Configuration["DatabaseProvider"];
            if (string.Equals(dbProvider, "Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                var sqliteConnection = builder.Configuration.GetConnectionString("SqliteConnection")
                    ?? "Data Source=/app/data/quanlysukien.db";
                builder.Services.AddDbContext<Web_quan_ly_su_kienContext>(options => options.UseSqlite(sqliteConnection));
            }
            else
            {
                var connectionString = builder.Configuration.GetConnectionString("Web_quan_ly_su_kienContext")
                    ?? throw new InvalidOperationException("Connection string 'Web_quan_ly_su_kienContext' not found.");
                builder.Services.AddDbContext<Web_quan_ly_su_kienContext>(options => options.UseSqlServer(connectionString));
            }

            builder.Services.AddIdentity<IdentityUser, IdentityRole>()
                            .AddEntityFrameworkStores<Web_quan_ly_su_kienContext>()
                            .AddDefaultTokenProviders();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
            });

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            var app = builder.Build();

            await SeedData.InitializeAsync(app.Services);

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            if (!string.Equals(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase))
            {
                app.UseHttpsRedirection();
            }

            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            await app.RunAsync();
        }
    }
}
