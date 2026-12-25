using Microsoft.EntityFrameworkCore;
using NineCafeWebApi.Models;

namespace NineCafeWebApi.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Module> Modules { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<RecommendationRule> RecommendationRules { get; set; }
        public DbSet<AccountingEntry> AccountingEntries { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ==========================================
            // 1. RolePermission (Role <-> Permission)
            // ==========================================
            modelBuilder.Entity<RolePermission>()
                .HasKey(rp => rp.Id);

            modelBuilder.Entity<RolePermission>()
                .HasIndex(rp => new { rp.RoleId, rp.PermissionId })
                .IsUnique();

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RolePermission>()
                .Property(rp => rp.AssignedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            // ==========================================
            // 2. UserRole (User <-> Role)
            // ==========================================
            modelBuilder.Entity<UserRole>()
                .HasKey(ur => ur.Id);

            // A user can only be assigned to a specific role once
            modelBuilder.Entity<UserRole>()
                .HasIndex(ur => new { ur.UserId, ur.RoleId })
                .IsUnique();

            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(ur => ur.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<UserRole>()
                .Property(ur => ur.AssignedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            // ==========================================
            // 3. Unique Constraints & Defaults
            // ==========================================
            modelBuilder.Entity<User>()
                .Property(u => u.PublicId)
                .HasDefaultValueSql("NEWID()");

            modelBuilder.Entity<User>()
                .HasIndex(u => u.PublicId)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.PhoneNumber)
                .IsUnique();

            modelBuilder.Entity<Role>()
                .HasIndex(r => r.Name)
                .IsUnique();

            modelBuilder.Entity<Permission>()
                .HasIndex(p => p.Name)
                .IsUnique();

            modelBuilder.Entity<Module>()
                .HasIndex(m => m.Name)
                .IsUnique();

            // ==========================================
            // 4. Product & RecommendationRule (Knowledge Base)
            // ==========================================
            modelBuilder.Entity<Product>()
                .HasIndex(p => p.Sku)
                .IsUnique();

            modelBuilder.Entity<RecommendationRule>()
                .HasIndex(r => r.RuleCode)
                .IsUnique();

            modelBuilder.Entity<RecommendationRule>()
                .HasOne(r => r.TriggerProduct)
                .WithMany(p => p.TriggerRules)
                .HasForeignKey(r => r.TriggerSku)
                .HasPrincipalKey(p => p.Sku)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RecommendationRule>()
                .HasOne(r => r.TargetProduct)
                .WithMany(p => p.TargetRules)
                .HasForeignKey(r => r.TargetSku)
                .HasPrincipalKey(p => p.Sku)
                .OnDelete(DeleteBehavior.Restrict);

            // ==========================================
            // 5. AccountingEntry (General Ledger)
            // ==========================================
            modelBuilder.Entity<AccountingEntry>()
                .HasIndex(a => a.ReferenceCode)
                .IsUnique();

            modelBuilder.Entity<AccountingEntry>()
                .HasIndex(a => a.EntryDate);

            modelBuilder.Entity<AccountingEntry>()
                .HasOne(a => a.CreatedByUser)
                .WithMany()
                .HasForeignKey(a => a.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
