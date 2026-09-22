using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DataAccess;

public class FarmeOrtDbContext : DbContext
{
    public FarmeOrtDbContext(DbContextOptions<FarmeOrtDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureUser(modelBuilder);
    }

    private static void ConfigureUser(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.HasIndex(u => u.Email).IsUnique();
            user.HasIndex(u => u.Nickname).IsUnique();
        });
    }
}
