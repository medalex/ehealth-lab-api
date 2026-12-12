using EHealth.Lab.Models;
using Microsoft.EntityFrameworkCore;

namespace EHealth.Lab.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<LabResult> LabResults => Set<LabResult>();
    public DbSet<LabStaff> LabStaff => Set<LabStaff>();
    public DbSet<LabStaffCredential> LabStaffCredentials => Set<LabStaffCredential>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LabResult>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Formula).HasConversion<string>();
        });

        // One credential per staff member, one staff member per login; a staff member removed takes the
        // credential along.
        modelBuilder.Entity<LabStaffCredential>(c =>
        {
            c.HasIndex(x => x.Login).IsUnique();
            c.HasIndex(x => x.StaffId).IsUnique();
            c.HasOne<LabStaff>().WithMany().HasForeignKey(x => x.StaffId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
