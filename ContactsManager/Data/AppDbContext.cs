using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ContactsManager.Data
{
    public class AppDbContext : Microsoft.EntityFrameworkCore.DbContext
    {
        public DbSet<Models.Customer> Customers { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                // Build the configuration to read from the JSON file
                IConfigurationRoot configuration = new ConfigurationBuilder()
                    .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                    .Build();

                // Get the connection string
                string? connectionString = configuration.GetConnectionString("DefaultConnection");

                // Use the string
                optionsBuilder.UseSqlServer(connectionString);
            }
        }
    }
}
