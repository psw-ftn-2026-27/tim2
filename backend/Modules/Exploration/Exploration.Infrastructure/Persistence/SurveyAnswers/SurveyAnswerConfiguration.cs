using Exploration.Domain.SurveyAnswers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.SurveyAnswers;

internal static class SurveyAnswerConfiguration
{
    public static void ConfigureSurveyAnswers(this ModelBuilder modelBuilder)
    {
        ConfigureSurveyAnswer(modelBuilder.Entity<SurveyAnswer>());
    }

    private static void ConfigureSurveyAnswer(EntityTypeBuilder<SurveyAnswer> builder)
    {
        builder.HasIndex(answer => new { answer.SurveyId, answer.TouristId }).IsUnique();

        builder.OwnsOne(answer => answer.Choices, choices =>
        {
            choices.PrimitiveCollection(c => c.Difficulties).ElementType().HasConversion<string>();
            choices.Property(c => c.Transport).HasConversion<string>().HasMaxLength(20);
            choices.OwnsOne(c => c.Location);
            choices.Navigation(c => c.Location).IsRequired();
        });
        builder.Navigation(answer => answer.Choices).IsRequired();
    }
}
