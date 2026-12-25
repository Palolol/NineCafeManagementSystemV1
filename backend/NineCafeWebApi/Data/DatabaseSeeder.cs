using Microsoft.EntityFrameworkCore;
using NineCafeWebApi.Authorization;
using NineCafeWebApi.Models;

namespace NineCafeWebApi.Data
{
    public static class DatabaseSeeder
    {
        public static async Task SeedAsync(AppDbContext context)
        {
            // =========================================================
            // 1. SEED MODULES
            // =========================================================
            var moduleNames = Perm.GetAll()
                .Select(p => p.Split('.')[0].ToUpper())
                .Distinct()
                .ToList();

            foreach (var moduleName in moduleNames)
            {
                var existingModule = await context.Modules
                    .FirstOrDefaultAsync(m => m.Name.ToUpper() == moduleName);

                if (existingModule == null)
                {
                    context.Modules.Add(new Module
                    {
                        Name = moduleName,
                        Description = $"Module for {moduleName.ToLower()} operations.",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
            }
            await context.SaveChangesAsync();

            // Cache modules into memory for quick ID lookup
            var modulesDict = await context.Modules
                .ToDictionaryAsync(m => m.Name.ToUpper(), m => m.Id);

            // =========================================================
            // 2. SEED ROLE ("Admin")
            // =========================================================
            var adminRole = await context.Roles
                .Include(r => r.RolePermissions)
                .FirstOrDefaultAsync(r => r.Name == "Admin");

            if (adminRole == null)
            {
                adminRole = new Role
                {
                    Name = "Admin",
                    Description = "Administrator role with full permissions.",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                context.Roles.Add(adminRole);
                await context.SaveChangesAsync();
            }

            // =========================================================
            // 3. SEED PERMISSIONS
            // =========================================================
            var allPermCodes = Perm.GetAll();

            foreach (var permCode in allPermCodes)
            {
                var existingPerm = await context.Permissions
                    .FirstOrDefaultAsync(p => p.Name.ToLower() == permCode.ToLower());

                if (existingPerm == null)
                {
                    var prefix = permCode.Split('.')[0].ToUpper();
                    int moduleId = modulesDict[prefix];

                    existingPerm = new Permission
                    {
                        Name = permCode,
                        Description = $"Allows {permCode}",
                        ModuleId = moduleId,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    context.Permissions.Add(existingPerm);
                    await context.SaveChangesAsync();
                }

                // =========================================================
                // 4. ASSIGN PERMISSION TO "Admin" ROLE
                // =========================================================
                bool alreadyAssigned = adminRole.RolePermissions
                    .Any(rp => rp.PermissionId == existingPerm.Id);

                if (!alreadyAssigned)
                {
                    adminRole.RolePermissions.Add(new RolePermission
                    {
                        RoleId = adminRole.Id,
                        PermissionId = existingPerm.Id
                    });
                }
            }
            await context.SaveChangesAsync();

            // =========================================================
            // 5. SEED ADMIN USER
            // Username: admin
            // FullName: System Admin
            // Email: admin@ninecafe.local
            // Password: Abcd1234% (Hashed with BCrypt)
            // Phone: 012345678
            // IsActive: true
            // =========================================================
            bool adminUserExists = await context.Users
                .AnyAsync(u => u.Username.ToLower() == "admin" || u.Email.ToLower() == "admin@ninecafe.local");

            if (!adminUserExists)
            {
                string passwordHash = BCrypt.Net.BCrypt.HashPassword("Abcd1234%");

                var adminUser = new User
                {
                    Username = "admin",
                    FullName = "System Admin",
                    Email = "admin@ninecafe.local",
                    PasswordHash = passwordHash,
                    PhoneNumber = "012345678",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    UserRoles = new List<UserRole>
                    {
                        new UserRole { RoleId = adminRole.Id }
                    }
                };

                context.Users.Add(adminUser);
                await context.SaveChangesAsync();
            }

            // =========================================================
            // 6. SEED SAMPLE PRODUCTS (for POS & Knowledge Base Demo)
            // =========================================================
            if (!await context.Products.AnyAsync())
            {
                var now = DateTime.UtcNow;
                context.Products.AddRange(
                    new Product { Sku = "CF-001", Name = "Espresso", Category = "Coffee", Price = 2.00m, Stock = 50, Status = "active", CreatedAt = now, UpdatedAt = now },
                    new Product { Sku = "CF-002", Name = "Iced Latte", Category = "Coffee", Price = 3.00m, Stock = 40, Status = "active", CreatedAt = now, UpdatedAt = now },
                    new Product { Sku = "CF-003", Name = "Americano", Category = "Coffee", Price = 2.50m, Stock = 45, Status = "active", CreatedAt = now, UpdatedAt = now },
                    new Product { Sku = "TE-001", Name = "Matcha Latte", Category = "Tea", Price = 3.50m, Stock = 30, Status = "active", CreatedAt = now, UpdatedAt = now },
                    new Product { Sku = "BK-001", Name = "Butter Croissant", Category = "Bakery", Price = 2.50m, Stock = 20, Status = "active", CreatedAt = now, UpdatedAt = now },
                    new Product { Sku = "BK-002", Name = "Blueberry Muffin", Category = "Bakery", Price = 2.75m, Stock = 15, Status = "active", CreatedAt = now, UpdatedAt = now },
                    new Product { Sku = "BK-003", Name = "Chocolate Cookie", Category = "Bakery", Price = 1.50m, Stock = 0, Status = "active", CreatedAt = now, UpdatedAt = now },
                    new Product { Sku = "AD-001", Name = "Strawberry Jam", Category = "Add-on", Price = 0.75m, Stock = 35, Status = "active", CreatedAt = now, UpdatedAt = now },
                    new Product { Sku = "AD-002", Name = "Vanilla Syrup", Category = "Add-on", Price = 0.50m, Stock = 60, Status = "active", CreatedAt = now, UpdatedAt = now },
                    new Product { Sku = "AD-003", Name = "Oat Milk", Category = "Add-on", Price = 1.00m, Stock = 25, Status = "inactive", CreatedAt = now, UpdatedAt = now }
                );
                await context.SaveChangesAsync();
            }

            // =========================================================
            // 7. SEED SAMPLE RECOMMENDATION RULES (IF-THEN Knowledge Base)
            // Includes: multi-hop chain, priority tie-breaker, out-of-stock
            // target, inactive product target, and inactive rule.
            // =========================================================
            if (!await context.RecommendationRules.AnyAsync())
            {
                var now = DateTime.UtcNow;
                context.RecommendationRules.AddRange(
                    new RecommendationRule { RuleCode = "REC-001", TriggerSku = "CF-001", TargetSku = "BK-001", Priority = 10, Reason = "Espresso pairs classically with a fresh butter croissant.", Status = "active", CreatedAt = now, UpdatedAt = now },
                    new RecommendationRule { RuleCode = "REC-002", TriggerSku = "BK-001", TargetSku = "AD-001", Priority = 8, Reason = "Add strawberry jam to complement the warm butter croissant.", Status = "active", CreatedAt = now, UpdatedAt = now },
                    new RecommendationRule { RuleCode = "REC-003", TriggerSku = "CF-001", TargetSku = "AD-002", Priority = 10, Reason = "Vanilla syrup balances the bold taste of espresso.", Status = "active", CreatedAt = now, UpdatedAt = now },
                    new RecommendationRule { RuleCode = "REC-004", TriggerSku = "CF-002", TargetSku = "BK-002", Priority = 7, Reason = "Blueberry muffin is a popular sweet pairing with Iced Latte.", Status = "active", CreatedAt = now, UpdatedAt = now },
                    new RecommendationRule { RuleCode = "REC-005", TriggerSku = "CF-003", TargetSku = "BK-003", Priority = 9, Reason = "Chocolate cookie complements Americano.", Status = "active", CreatedAt = now, UpdatedAt = now },
                    new RecommendationRule { RuleCode = "REC-006", TriggerSku = "TE-001", TargetSku = "AD-003", Priority = 6, Reason = "Oat milk enhances creamy Matcha Latte.", Status = "active", CreatedAt = now, UpdatedAt = now },
                    new RecommendationRule { RuleCode = "REC-007", TriggerSku = "TE-001", TargetSku = "BK-002", Priority = 5, Reason = "Matcha Latte pairs gently with a blueberry muffin.", Status = "active", CreatedAt = now, UpdatedAt = now },
                    new RecommendationRule { RuleCode = "REC-008", TriggerSku = "CF-002", TargetSku = "AD-002", Priority = 12, Reason = "Seasonal promo rule (currently disabled).", Status = "inactive", CreatedAt = now, UpdatedAt = now }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}
