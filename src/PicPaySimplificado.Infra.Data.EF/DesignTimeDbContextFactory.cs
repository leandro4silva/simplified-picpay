using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PicPaySimplificado.Infra.Data.EF;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PicPaySimplificadoDbContext>
{
    public PicPaySimplificadoDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PicPaySimplificadoDbContext>();
        var connectionString = "Host=localhost;Port=5432;Database=picpay_db;Username=picpay;Password=picpay";
        optionsBuilder.UseNpgsql(connectionString);
        return new PicPaySimplificadoDbContext(optionsBuilder.Options);
    }
}
