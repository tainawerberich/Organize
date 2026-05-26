using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Organize.Models;

namespace Organize.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Project> Projects => Set<Project>();
        public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
        public DbSet<BudgetItem> BudgetItems => Set<BudgetItem>();
        public DbSet<Transaction> Transactions => Set<Transaction>();
        public DbSet<Document> Documents => Set<Document>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<UserRole> UserRoles => Set<UserRole>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();

            modelBuilder.Entity<Project>()
                .HasOne(p => p.Owner)
                .WithMany(u => u.OwnedProjects)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProjectMember>()
                .HasOne(pm => pm.Project).WithMany(p => p.Members).HasForeignKey(pm => pm.ProjectId);
            modelBuilder.Entity<ProjectMember>()
                .HasOne(pm => pm.User).WithMany(u => u.ProjectMemberships).HasForeignKey(pm => pm.UserId);

            modelBuilder.Entity<BudgetItem>()
                .Property(b => b.AmountPlanned).HasColumnType("decimal(18,2)");
            // Map ItemType column (enum 'custeio','capital' in MySQL)
            modelBuilder.Entity<BudgetItem>()
                .Property(b => b.ItemType)
                .HasColumnType("enum('custeio','capital')")
                .HasDefaultValue("custeio");

            modelBuilder.Entity<Transaction>()
                .Property(t => t.Amount).HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Document>()
                .HasOne(d => d.Project).WithMany(p => p.Documents).HasForeignKey(d => d.ProjectId);

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Project).WithMany(p => p.Transactions).HasForeignKey(t => t.ProjectId);

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.BudgetItem).WithMany(b => b.Transactions).HasForeignKey(t => t.BudgetItemId).OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.RecordedBy).WithMany(u => u.Transactions).HasForeignKey(t => t.RecordedById).OnDelete(DeleteBehavior.Restrict);

            // Roles and UserRoles
            modelBuilder.Entity<Role>()
                .HasIndex(r => r.Name).IsUnique();

            modelBuilder.Entity<UserRole>()
                .HasKey(ur => new { ur.UserId, ur.RoleId });
            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.User).WithMany(u => u.UserRoles).HasForeignKey(ur => ur.UserId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.Role).WithMany(r => r.UserRoles).HasForeignKey(ur => ur.RoleId).OnDelete(DeleteBehavior.Cascade);

            // RefreshTokens
            modelBuilder.Entity<RefreshToken>()
                .HasOne(rt => rt.User).WithMany(u => u.RefreshTokens).HasForeignKey(rt => rt.UserId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<RefreshToken>()
                .HasIndex(rt => rt.UserId);
            modelBuilder.Entity<RefreshToken>()
                .Property(rt => rt.Token).HasMaxLength(500);
        }
    }
}
