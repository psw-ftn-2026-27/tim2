using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.BudgetPlans;

namespace Payment.Infrastructure.Persistence.BudgetPlans;

internal static class BudgetPlanConfiguration
{
    public static void ConfigureBudgetPlans(this ModelBuilder modelBuilder)
    {
        ConfigureBudgetPlan(modelBuilder.Entity<BudgetPlan>());
    }

    private static void ConfigureBudgetPlan(EntityTypeBuilder<BudgetPlan> builder)
    {
        builder.HasIndex(plan => plan.TouristId);
        builder.Property(plan => plan.Name).HasMaxLength(BudgetPlan.MaxNameLength);

        builder.OwnsOne(plan => plan.Period, period =>
        {
            period.Property(p => p.StartsOn).HasColumnName("StartsOn");
            period.Property(p => p.EndsOn).HasColumnName("EndsOn");
        });
        builder.Navigation(plan => plan.Period).IsRequired();
    }
}
