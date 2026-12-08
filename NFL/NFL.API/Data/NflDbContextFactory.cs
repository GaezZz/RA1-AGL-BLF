
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace NFL.API.Data
{
    public class NflDbContextFactory : IDesignTimeDbContextFactory<NflDbContext>
    {
        public NflDbContext CreateDbContext(string[] args)
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .AddJsonFile(
                    $"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json",
                    optional: true)
                .AddEnvironmentVariables()
                .Build();

            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "No se encontró la cadena de conexión DefaultConnection.");

            var optionsBuilder = new DbContextOptionsBuilder<NflDbContext>();

            optionsBuilder.UseMySQL(connectionString);

            return new NflDbContext(optionsBuilder.Options);
        }
    }
}
