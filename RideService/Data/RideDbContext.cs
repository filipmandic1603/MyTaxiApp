using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace RideService.Data
{
    public class RideDbContext : DbContext
    {
        public RideDbContext(DbContextOptions<RideDbContext> options) : base(options) { }
        public DbSet<Ride> Rides { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Ride>()
                .HasKey(r => r.Id);  

            modelBuilder.Entity<Ride>()
                .Property(r => r.DriverEmail)
                .IsRequired(false);  

            modelBuilder.Entity<Ride>()
                .Property(r => r.EstimatedCost)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Ride>()
                .Property(r => r.EstimatedTime)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Ride>()
                .Property(r => r.RideStatus)
                .HasConversion<string>();  

            modelBuilder.Entity<Ride>()
                .HasIndex(r => new { r.UserId, r.RideStatus }); 
        }
    }
}
