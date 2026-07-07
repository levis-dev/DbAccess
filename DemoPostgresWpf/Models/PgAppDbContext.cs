using Microsoft.EntityFrameworkCore;

namespace DemoPostgresWpf.Models
{
    public class PgAppDbContext : DbContext
    {
        public PgAppDbContext(DbContextOptions<PgAppDbContext> options) : base(options) { }
        public DbSet<PgProduct> PgProducts { get; set; }
    }
}