using Microsoft.EntityFrameworkCore;
using PicPaySimplificado.Domain.Entities;

namespace PicPaySimplificado.Infra.Data.EF;

public class PicPaySimplificadoDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<Transfer> Transfers => Set<Transfer>();

    public PicPaySimplificadoDbContext(DbContextOptions<PicPaySimplificadoDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PicPaySimplificadoDbContext).Assembly);
    }
}
