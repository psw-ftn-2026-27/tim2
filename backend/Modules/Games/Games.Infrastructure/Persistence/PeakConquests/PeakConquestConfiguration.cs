using Games.Domain.PeakConquests;
using Games.Domain.SocialChallengeContents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.PeakConquests;

internal static class PeakConquestConfiguration
{
    public static void ConfigurePeakConquests(this ModelBuilder modelBuilder)
    {
        ConfigurePeakConquest(modelBuilder.Entity<PeakConquest>());
        ConfigurePeakChallenge(modelBuilder.Entity<PeakChallenge>());
    }

    private static void ConfigurePeakConquest(EntityTypeBuilder<PeakConquest> builder)
    {
        builder.Property(conquest => conquest.Name).HasMaxLength(60);
        builder.Property(conquest => conquest.Description).HasMaxLength(1000);
        builder.Property(conquest => conquest.Difficulty).HasConversion<string>().HasMaxLength(20);
        builder.Property(conquest => conquest.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasMany(conquest => conquest.Challenges)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(conquest => conquest.Challenges).AutoInclude();

        // PostgreSQL's xmin changes with every update of the row. As a concurrency token it makes the second of two
        // simultaneous changes fail when it saves. The challenges are in their own table, so every change of them
        // must also set LastChangedAt; otherwise the conquest's row and its xmin would stay the same.
        builder.Property<uint>("xmin").IsRowVersion();
    }

    private static void ConfigurePeakChallenge(EntityTypeBuilder<PeakChallenge> builder)
    {
        builder.ToTable("PeakChallenges");
        builder.Property(challenge => challenge.Id).ValueGeneratedNever();

        builder.OwnsOne(challenge => challenge.Content, ConfigureContent);
        builder.Navigation(challenge => challenge.Content).IsRequired();
    }

    private static void ConfigureContent(OwnedNavigationBuilder<PeakChallenge, SocialChallengeContent> content)
    {
        content.Property(challengeContent => challengeContent.Name).HasMaxLength(60);
        content.Property(challengeContent => challengeContent.CompletionMessage).HasMaxLength(200);

        content.OwnsOne(challengeContent => challengeContent.Window);
        content.Navigation(challengeContent => challengeContent.Window).IsRequired();

        content.OwnsOne(challengeContent => challengeContent.Location);
    }
}
