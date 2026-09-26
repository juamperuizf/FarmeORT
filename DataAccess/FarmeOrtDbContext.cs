using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DataAccess;

public class FarmeOrtDbContext(DbContextOptions<FarmeOrtDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Skill> Skills => Set<Skill>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureUser(modelBuilder);
        ConfigureSkill(modelBuilder);
    }

    private static void ConfigureUser(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.HasIndex(u => u.Email).IsUnique();
            user.HasIndex(u => u.Nickname).IsUnique();
        });
    }

    private static void ConfigureSkill(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Skill>(skill =>
        {
            skill.HasIndex(s => s.Code).IsUnique();
        });
    }
}
