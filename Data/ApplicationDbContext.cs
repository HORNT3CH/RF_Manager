using Microsoft.EntityFrameworkCore;
using RF_Manager.Models;
using System.Collections.Generic;
using System.Reflection.Emit;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<RfUnit> RfUnits { get; set; }
    public DbSet<Motor> Motors { get; set; }
    public DbSet<RfAssignment> RfAssignments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<RfUnit>()
            .HasIndex(r => r.RfNumber)
            .IsUnique();

        modelBuilder.Entity<Motor>()
            .HasIndex(m => m.MotorId)
            .IsUnique();

        modelBuilder.Entity<RfAssignment>()
            .HasOne(a => a.RfUnit)
            .WithMany(r => r.RfAssignments)
            .HasForeignKey(a => a.RfUnitId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RfAssignment>()
            .HasOne(a => a.Motor)
            .WithMany(m => m.RfAssignments)
            .HasForeignKey(a => a.MotorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}