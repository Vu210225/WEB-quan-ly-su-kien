using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Web_quan_ly_su_kien.Models;

namespace Web_quan_ly_su_kien.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<Web_quan_ly_su_kienContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

            var logger = scope.ServiceProvider.GetService<ILoggerFactory>()?.CreateLogger("SeedData");

            if (context.Database.IsSqlite())
            {
                try
                {
                    var dataSource = context.Database.GetDbConnection().DataSource;
                    var directory = Path.GetDirectoryName(dataSource);
                    if (!string.IsNullOrEmpty(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }
                    await context.Database.EnsureCreatedAsync();
                }
                catch (Exception ex)
                {
                    logger?.LogError(ex, "Không thể khởi tạo cơ sở dữ liệu SQLite.");
                    return;
                }
            }
            else
            {
                const int maxRetries = 10;
                for (int attempt = 1; attempt <= maxRetries; attempt++)
                {
                    try
                    {
                        if (context.Database.GetMigrations().Any())
                        {
                            await context.Database.MigrateAsync();
                        }
                        break;
                    }
                    catch (Exception ex) when (attempt < maxRetries)
                    {
                        logger?.LogWarning(ex, "Database chưa sẵn sàng (lần thử {Attempt}/{MaxRetries}), thử lại sau 3 giây...", attempt, maxRetries);
                        await Task.Delay(TimeSpan.FromSeconds(3));
                    }
                    catch (Exception ex)
                    {
                        logger?.LogError(ex, "Không thể kết nối hoặc migrate database.");
                        return;
                    }
                }
            }

            try
            {

                // 1. Khởi tạo 2 vai trò: Admin và User
                string[] roles = ["Admin", "User"];
                foreach (var role in roles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        await roleManager.CreateAsync(new IdentityRole(role));
                    }
                }

                // 2. Tài khoản Admin mặc định
                var adminEmail = "admin@event.com";
                var adminUser = await userManager.FindByEmailAsync(adminEmail);
                if (adminUser == null)
                {
                    adminUser = new IdentityUser
                    {
                        UserName = adminEmail,
                        Email = adminEmail,
                        EmailConfirmed = true
                    };
                    var createAdmin = await userManager.CreateAsync(adminUser, "Admin@123");
                    if (createAdmin.Succeeded)
                    {
                        await userManager.AddToRoleAsync(adminUser, "Admin");
                    }
                }
                else if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }

                // 3. Tài khoản Người dùng mặc định để thử nghiệm
                var normalEmail = "user@event.com";
                var normalUser = await userManager.FindByEmailAsync(normalEmail);
                if (normalUser == null)
                {
                    normalUser = new IdentityUser
                    {
                        UserName = normalEmail,
                        Email = normalEmail,
                        EmailConfirmed = true
                    };
                    var createNormal = await userManager.CreateAsync(normalUser, "User@123");
                    if (createNormal.Succeeded)
                    {
                        await userManager.AddToRoleAsync(normalUser, "User");
                    }
                }
                else if (!await userManager.IsInRoleAsync(normalUser, "User"))
                {
                    await userManager.AddToRoleAsync(normalUser, "User");
                }

                // 4. Bộ dữ liệu mẫu Loại sự kiện (mã TEV...)
                var defaultTypes = new List<EventType>
                {
                    new EventType { Code = "TEV001", Name = "Hội thảo công nghệ" },
                    new EventType { Code = "TEV002", Name = "Âm nhạc & Giải trí" },
                    new EventType { Code = "TEV003", Name = "Thể thao" },
                    new EventType { Code = "TEV004", Name = "Triển lãm & Nghệ thuật" },
                    new EventType { Code = "TEV005", Name = "Giáo dục & Hướng nghiệp" }
                };

                var existingTypeCodes = await context.EventType
                    .Select(t => t.Code)
                    .ToHashSetAsync();

                var missingTypes = defaultTypes
                    .Where(t => !existingTypeCodes.Contains(t.Code))
                    .ToList();

                if (missingTypes.Count > 0)
                {
                    context.EventType.AddRange(missingTypes);
                    await context.SaveChangesAsync();
                }

                // 5. Bộ dữ liệu mẫu Sự kiện (mã EV...)
                if (!await context.Event.AnyAsync())
                {
                    var events = new List<Event>
                    {
                        new Event
                        {
                            Code = "EV001",
                            Name = "Ngày hội Trí tuệ Nhân tạo Việt Nam 2026",
                            EventDate = new DateTime(2026, 5, 15),
                            Location = "Trung tâm Hội nghị Quốc gia, Hà Nội",
                            EventTypeCode = "TEV001"
                        },
                        new Event
                        {
                            Code = "EV002",
                            Name = "Workshop Lập trình Web ASP.NET Core",
                            EventDate = new DateTime(2026, 6, 8),
                            Location = "Khu Công nghệ cao TP.HCM",
                            EventTypeCode = "TEV001"
                        },
                        new Event
                        {
                            Code = "EV003",
                            Name = "Đêm nhạc Acoustic Mùa Hè",
                            EventDate = new DateTime(2026, 6, 20),
                            Location = "Nhà hát Lớn Hà Nội",
                            EventTypeCode = "TEV002"
                        },
                        new Event
                        {
                            Code = "EV004",
                            Name = "Lễ hội Âm nhạc Biển Đà Nẵng",
                            EventDate = new DateTime(2026, 7, 12),
                            Location = "Công viên Biển Đông, Đà Nẵng",
                            EventTypeCode = "TEV002"
                        },
                        new Event
                        {
                            Code = "EV005",
                            Name = "Giải chạy Marathon Thành phố 2026",
                            EventDate = new DateTime(2026, 8, 2),
                            Location = "Quận 1, TP. Hồ Chí Minh",
                            EventTypeCode = "TEV003"
                        },
                        new Event
                        {
                            Code = "EV006",
                            Name = "Giải Cầu lông Sinh viên Mở rộng",
                            EventDate = new DateTime(2026, 9, 10),
                            Location = "Nhà thi đấu Phú Thọ, TP.HCM",
                            EventTypeCode = "TEV003"
                        },
                        new Event
                        {
                            Code = "EV007",
                            Name = "Triển lãm Nhiếp ảnh Sắc màu Việt Nam",
                            EventDate = new DateTime(2026, 9, 25),
                            Location = "Bảo tàng Mỹ thuật TP.HCM",
                            EventTypeCode = "TEV004"
                        },
                        new Event
                        {
                            Code = "EV008",
                            Name = "Không gian Nghệ thuật Đương đại",
                            EventDate = new DateTime(2026, 10, 18),
                            Location = "Trung tâm Nghệ thuật VCCA, Hà Nội",
                            EventTypeCode = "TEV004"
                        },
                        new Event
                        {
                            Code = "EV009",
                            Name = "Ngày hội Việc làm Công nghệ thông tin",
                            EventDate = new DateTime(2026, 11, 5),
                            Location = "Đại học Bách khoa TP.HCM",
                            EventTypeCode = "TEV005"
                        },
                        new Event
                        {
                            Code = "EV010",
                            Name = "Hội thảo Du học & Học bổng Quốc tế",
                            EventDate = new DateTime(2026, 11, 22),
                            Location = "Khách sạn Melia, Hà Nội",
                            EventTypeCode = "TEV005"
                        }
                    };

                    foreach (var ev in events)
                    {
                        ev.CreatedByUserId = adminUser?.Id;
                        ev.CreatedByEmail = adminEmail;
                        ev.IsCreatedByUser = false;
                        ev.CreatedAt = DateTime.Now;
                    }

                    context.Event.AddRange(events);
                    await context.SaveChangesAsync();
                }
            }
            catch
            {
                // Bỏ qua nếu database chưa sẵn sàng
            }
        }
    }
}
