using Games.Domain.TraitorGames;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.TraitorGames;

internal static class TraitorGameConfiguration
{
    public static void ConfigureTraitorGames(this ModelBuilder modelBuilder)
    {
        ConfigureTraitorGame(modelBuilder.Entity<TraitorGame>());
        ConfigureTraitorGamePlayer(modelBuilder.Entity<TraitorGamePlayer>());
        ConfigureTraitorTask(modelBuilder.Entity<TraitorTask>());
    }

    private static void ConfigureTraitorGame(EntityTypeBuilder<TraitorGame> builder)
    {
        builder.Property(game => game.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(game => game.FailureReason).HasConversion<string>().HasMaxLength(20);

        // Games stored before the allowed absence existed get its initial two minutes. The default of the type, zero, would
        // cancel a running game at the traitor's next check.
        builder.OwnsOne(
            game => game.Settings,
            settings => settings.Property(value => value.TraitorAbsenceLimit).HasDefaultValue(TimeSpan.FromMinutes(2)));
        builder.Navigation(game => game.Settings).IsRequired();

        builder.HasMany(game => game.Players)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(game => game.Players).AutoInclude();

        // In their own table, so a lock does not change the game's row; LastPointLockedAt and
        // LastLockStartRecordedAt do that instead.
        builder.OwnsMany(game => game.PointLocks, pointLocks => pointLocks.ToTable("TraitorPointLocks"));

        // PostgreSQL's xmin changes with every update of the row. As a concurrency token it makes the second of two
        // requests that both answer, vote, start or close the game fail when it saves.
        builder.Property<uint>("xmin").IsRowVersion();
    }

    private static void ConfigureTraitorGamePlayer(EntityTypeBuilder<TraitorGamePlayer> builder)
    {
        builder.ToTable("TraitorGamePlayers");
        builder.Property(player => player.Id).ValueGeneratedNever();
        builder.Property(player => player.Response).HasConversion<string>().HasMaxLength(20);

        // The game's key is a shadow property, so it is named here.
        builder.HasIndex("TraitorGameId", nameof(TraitorGamePlayer.PlayerId)).IsUnique();

        builder.HasMany(player => player.Tasks)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(player => player.Tasks).AutoInclude();

        // Empty until the player votes, so its column is nullable.
        builder.OwnsOne(player => player.Vote);
    }

    private static void ConfigureTraitorTask(EntityTypeBuilder<TraitorTask> builder)
    {
        builder.ToTable("TraitorTasks");
        builder.Property(task => task.Id).ValueGeneratedNever();

        // Empty until the player answers, so its columns are nullable.
        builder.OwnsOne(task => task.Answer);
    }
}
