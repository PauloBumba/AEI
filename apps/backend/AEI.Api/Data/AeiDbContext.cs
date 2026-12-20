using Microsoft.EntityFrameworkCore;

namespace AEI.Api.Data;

public class AeiDbContext(DbContextOptions<AeiDbContext> options) : DbContext(options)
{
    // Domínio será adicionado nas entregas seguintes (ver DOMAIN_MODEL.md)
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
    }
}
