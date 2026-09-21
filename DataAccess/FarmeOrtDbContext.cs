using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DataAccess;

public class FarmeOrtDbContext(DbContextOptions<FarmeOrtDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FarmeOrtDbContext).Assembly);
    }
}
