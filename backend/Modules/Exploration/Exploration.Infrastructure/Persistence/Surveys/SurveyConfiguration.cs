using Exploration.Domain.Surveys;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.Surveys;

internal static class SurveyConfiguration
{
    public static void ConfigureSurveys(this ModelBuilder modelBuilder)
    {
        ConfigureSurvey(modelBuilder.Entity<Survey>());
    }

    private static void ConfigureSurvey(EntityTypeBuilder<Survey> builder)
    {
        builder.Property(survey => survey.Status).HasConversion<string>().HasMaxLength(20);

        // PostgreSQL's xmin changes with every update of the row. As a concurrency token it makes the second of two
        // simultaneous fifth answers fail when it saves, instead of telling the author about the suggestion twice.
        builder.Property<uint>("xmin").IsRowVersion();
    }
}
