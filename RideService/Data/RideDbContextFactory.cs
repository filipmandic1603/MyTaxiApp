using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore;

namespace RideService.Data
{
    public class RideDbContextFactory : IDesignTimeDbContextFactory<RideDbContext>
    {
        public RideDbContext CreateDbContext(string[] args)
        {
            // Build configuration
            IConfigurationRoot configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json")
                .Build();

            var optionsBuilder = new DbContextOptionsBuilder<RideDbContext>();

            var connectionString = configuration.GetConnectionString("MySqlConnection");

            optionsBuilder.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 39)));

            return new RideDbContext(optionsBuilder.Options);
        }
    }
}
