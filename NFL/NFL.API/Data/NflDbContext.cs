using Microsoft.EntityFrameworkCore;
using NFL.API.Models;

namespace NFL.API.Data
{
    public class NflDbContext : DbContext
    {
        public NflDbContext(DbContextOptions<NflDbContext> options) : base(options)
        {
        }

        public DbSet<Contrato> Contratos => Set<Contrato>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Contrato>(entity =>
            {
                entity.ToTable("Contratos");
                entity.HasKey(c => c.IdContrato);

                entity.Property(c => c.Player).HasMaxLength(150);
                entity.Property(c => c.Team).HasMaxLength(100);
                entity.Property(c => c.Position).HasMaxLength(20);

                entity.Property(c => c.Value).HasPrecision(18, 2);
                entity.Property(c => c.Guaranteed).HasPrecision(18, 2);
                entity.Property(c => c.Height).HasPrecision(5, 2);
            });
        }
    }
}