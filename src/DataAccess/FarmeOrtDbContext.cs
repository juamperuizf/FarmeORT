using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DataAccess;

public class FarmeOrtDbContext(DbContextOptions<FarmeOrtDbContext> options) : DbContext(options)
{
    private static readonly ValueConverter<DateTime, DateTime> ReadAsUtc =
        new(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public DbSet<User> Users => Set<User>();
    public DbSet<Tournament> Tournaments => Set<Tournament>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<PlayerSkill> PlayerSkills => Set<PlayerSkill>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Round> Rounds => Set<Round>();
    public DbSet<Battle> Battles => Set<Battle>();
    public DbSet<SkillLaunch> SkillLaunches => Set<SkillLaunch>();
    public DbSet<EloRule> EloRules => Set<EloRule>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureUser(modelBuilder);
        ConfigureTournament(modelBuilder);
        ConfigureSkill(modelBuilder);
        ConfigurePlayerSkill(modelBuilder);
        ConfigureEnrollment(modelBuilder);
        ConfigureRound(modelBuilder);
        ConfigureBattle(modelBuilder);
        ConfigureSkillLaunch(modelBuilder);
        ConfigureEloRule(modelBuilder);
        ConfigureAuditEntry(modelBuilder);
    }

    private static void ConfigureAuditEntry(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditEntry>(entry =>
        {
            entry.Property(e => e.OccurredAt)
                .HasConversion(ReadAsUtc);
            entry.Property(e => e.Entity).HasConversion<string>().HasMaxLength(20);
            entry.Property(e => e.Description).HasMaxLength(500);
            entry.Property(e => e.UserNickname).HasMaxLength(20);
            entry.HasOne<User>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Restrict);
            entry.HasIndex(e => new { e.Entity, e.EntityId, e.OccurredAt });
        });
    }

    private static void ConfigureUser(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.HasIndex(u => u.Email).IsUnique();
            user.HasIndex(u => u.Nickname).IsUnique();
        });
    }

    private static void ConfigureTournament(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tournament>(tournament =>
        {
            tournament.HasIndex(t => t.Code).IsUnique();
            tournament.Property(t => t.SuspensionReason).HasMaxLength(200);
            tournament.HasOne(t => t.Organizer)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);
            tournament.HasOne(t => t.Champion)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);
            tournament.HasOne<EloRule>()
                .WithMany()
                .HasForeignKey(t => t.EloRuleId)
                .OnDelete(DeleteBehavior.Restrict);
            tournament.HasMany(t => t.RequiredSkills)
                .WithMany()
                .UsingEntity("RequiredSkills");
        });
    }

    private static void ConfigureSkill(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Skill>(skill =>
        {
            skill.HasIndex(s => s.Code).IsUnique();
        });
    }

    private static void ConfigurePlayerSkill(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlayerSkill>(playerSkill =>
        {
            playerSkill.HasKey(declaration => new { declaration.PlayerId, declaration.SkillId });
            playerSkill.HasOne(declaration => declaration.Player)
                .WithMany()
                .HasForeignKey(declaration => declaration.PlayerId);
            playerSkill.HasOne(declaration => declaration.Skill)
                .WithMany()
                .HasForeignKey(declaration => declaration.SkillId);
        });
    }

    private static void ConfigureEnrollment(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Enrollment>(enrollment =>
        {
            enrollment.Property(e => e.RegisteredAt)
                .HasConversion(ReadAsUtc);
            enrollment.HasOne(e => e.Player)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);
            enrollment.HasOne(e => e.Tournament)
                .WithMany(t => t.Enrollments)
                .OnDelete(DeleteBehavior.Restrict);

            enrollment.HasIndex("TournamentId", "PlayerId")
                .IsUnique()
                .HasFilter("[Status] = 0");
        });
    }

    private static void ConfigureRound(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Round>(round =>
        {
            round.HasOne(r => r.Tournament).WithMany(t => t.Rounds).HasForeignKey("TournamentId");
            round.HasIndex("TournamentId", nameof(Round.Number)).IsUnique();
        });
    }

    private static void ConfigureBattle(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Battle>(battle =>
        {
            battle.HasOne(b => b.Round).WithMany(r => r.Battles).HasForeignKey("RoundId");
            battle.HasOne(b => b.PlayerA).WithMany().OnDelete(DeleteBehavior.Restrict);
            battle.HasOne(b => b.PlayerB).WithMany().OnDelete(DeleteBehavior.Restrict);
            battle.HasOne(b => b.StartingPlayer).WithMany().OnDelete(DeleteBehavior.Restrict);
            battle.HasOne(b => b.CurrentPlayer).WithMany().IsRequired(false).OnDelete(DeleteBehavior.Restrict);
            battle.HasOne(b => b.Winner).WithMany().OnDelete(DeleteBehavior.Restrict);
            battle.Property(b => b.Comment).HasMaxLength(500);
        });
    }

    private static void ConfigureSkillLaunch(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SkillLaunch>(launch =>
        {
            launch.Property(l => l.LaunchedAt)
                .HasConversion(ReadAsUtc);
            launch.HasOne(l => l.Battle).WithMany(b => b.Launches).HasForeignKey("BattleId");
            launch.HasOne(l => l.Player).WithMany().OnDelete(DeleteBehavior.Restrict);
            launch.HasOne(l => l.Skill).WithMany().OnDelete(DeleteBehavior.Restrict);
            launch.HasIndex("BattleId", nameof(SkillLaunch.TurnNumber)).IsUnique();
        });
    }

    private static void ConfigureEloRule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EloRule>(rule =>
        {
            rule.HasIndex(r => r.Name).IsUnique();
            rule.Property(r => r.Name).HasMaxLength(30);
            rule.HasData(new { Id = EloRule.StandardId, Name = EloRule.StandardName, KFactor = EloRule.StandardKFactor });
        });
    }
}
