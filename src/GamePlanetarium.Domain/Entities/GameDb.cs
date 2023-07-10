using GamePlanetarium.Domain.Entities.GameData;
using GamePlanetarium.Domain.Entities.Statistics;
using Microsoft.EntityFrameworkCore;

namespace GamePlanetarium.Domain.Entities;

public class GameDb : DbContext
{
    public DbSet<AnswerEntity> Answers => Set<AnswerEntity>();
    public DbSet<AnswerTranslationEntity> AnswerTranslations => Set<AnswerTranslationEntity>();
    public DbSet<QuestionImageEntity> QuestionImages => Set<QuestionImageEntity>();
    public DbSet<QuestionEntity> Questions => Set<QuestionEntity>();
    public DbSet<QuestionTranslationEntity> QuestionTranslations => Set<QuestionTranslationEntity>();
    public DbSet<QuestionStatisticsDataEntity> QuestionStatistics => Set<QuestionStatisticsDataEntity>();
    public DbSet<GameStatisticsDataEntity> GameStatistics => Set<GameStatisticsDataEntity>();

    private readonly string? _connectionString;

    public GameDb(string connectionString)
    {
        ArgumentNullException.ThrowIfNull(connectionString);
        _connectionString = connectionString;
    }

    public GameDb(DbContextOptions<GameDb> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GameStatisticsDataEntity>()
                    .Property(e => e.DateStamp)
                    .HasConversion(
                        v => v.ToDateTime(TimeOnly.Parse("00:00 AM")),
                        v => DateOnly.FromDateTime(v));

        modelBuilder.Entity<QuestionEntity>()
                    .HasIndex(q => q.QuestionNumber)
                    .IsUnique();

        modelBuilder.Entity<QuestionTranslationEntity>()
                    .HasIndex(t => new { t.QuestionId, t.LanguageCode })
                    .IsUnique();

        modelBuilder.Entity<QuestionTranslationEntity>()
                    .HasOne(t => t.Question)
                    .WithMany(q => q.Translations)
                    .HasForeignKey(t => t.QuestionId)
                    .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<QuestionTranslationEntity>()
                    .HasOne(t => t.QuestionImage)
                    .WithMany(i => i.QuestionTranslations)
                    .HasForeignKey(t => t.QuestionImageId)
                    .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<AnswerEntity>()
                    .HasIndex(a => new { a.QuestionId, a.AnswerOrder })
                    .IsUnique();

        modelBuilder.Entity<AnswerEntity>()
                    .HasOne(a => a.Question)
                    .WithMany(q => q.Answers)
                    .HasForeignKey(a => a.QuestionId)
                    .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AnswerTranslationEntity>()
                    .HasIndex(t => new { t.AnswerId, t.LanguageCode })
                    .IsUnique();

        modelBuilder.Entity<AnswerTranslationEntity>()
                    .HasOne(t => t.Answer)
                    .WithMany(a => a.Translations)
                    .HasForeignKey(t => t.AnswerId)
                    .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<QuestionStatisticsDataEntity>()
                    .HasOne(q => q.Game)
                    .WithMany(g => g.QuestionsStatistics)
                    .OnDelete(DeleteBehavior.Cascade);

        base.OnModelCreating(modelBuilder);
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (_connectionString is not null)
        {
            optionsBuilder.UseSqlServer(_connectionString);
        }
        optionsBuilder.LogTo(Console.WriteLine);
    }
}
