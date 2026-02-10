using Microsoft.EntityFrameworkCore;

namespace Team_CAnchor.Models.Data
{
    public class FrieghtManagementContext : DbContext
    {
        public FrieghtManagementContext(DbContextOptions<FrieghtManagementContext> options)
          : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Contract> Contracts { get; set; }

        // Requirement: Uncommented and added ComplianceLog
        public DbSet<ComplianceLog> ComplianceLogs { get; set; }

        public DbSet<RenewalAlert> RenewalAlerts { get; set; } // Your code uses this name
        public DbSet<Version> Versions { get; set; }

    

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 1. ComplianceLog Mapping
            modelBuilder.Entity<ComplianceLog>(entity =>
            {
                entity.Property(e => e.CheckDate)
                      .HasColumnName("checkDate")
                      .HasDefaultValueSql("GETDATE()");
            });

            // 2. Version Mapping (Handling Multiple Cascade Paths)
            modelBuilder.Entity<Models.Version>(entity =>
            {
                entity.HasOne(v => v.Contract)
                      .WithMany()
                      .HasForeignKey(v => v.ContractId)
                      .OnDelete(DeleteBehavior.Restrict); // Prevents circular deletes

                entity.HasOne(v => v.User)
                      .WithMany()
                      .HasForeignKey(v => v.UserId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // 3. RenewalAlert Mapping
            modelBuilder.Entity<RenewalAlert>(entity =>
            {
                entity.HasOne(r => r.Contract)
                      .WithMany()
                      .HasForeignKey(r => r.contractId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}