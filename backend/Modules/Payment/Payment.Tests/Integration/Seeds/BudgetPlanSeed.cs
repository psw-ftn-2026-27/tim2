using Payment.Application.Discounts;
using Payment.Domain.BudgetPlans;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

// The third explorer bought Skadarlija (800 EC, partly with a gift card), Kalemegdan (500 EC) and the
// Fortress with a coupon (1200 - 180 EC) today, so a plan holding today has spent 2320 EC. The refunded
// Mountain tour does not count.
internal static class BudgetPlanSeed
{
    public const int ThirdExplorerSpentToday = 800 + 500 + 1200 - 180;

    public static readonly BudgetPlan ThirdExplorerRoomyPlan;
    // 2500 EC, so 2320 EC spent is above 80 % and 180 EC is left.
    public static readonly BudgetPlan ThirdExplorerNearlySpentPlan;
    // 4000 EC, so 2320 EC spent is below 80 % and the 1025 EC of the third explorer's cart takes it above.
    public static readonly BudgetPlan ThirdExplorerHalfSpentPlan;
    public static readonly BudgetPlan ThirdExplorerPastPlan;
    // Starts in ten days, so none of today's purchases count in it.
    public static readonly BudgetPlan ThirdExplorerUpcomingPlan;
    public static readonly BudgetPlan SecondExplorerPlan;

    static BudgetPlanSeed()
    {
        var today = DiscountCalendar.Today();

        ThirdExplorerRoomyPlan = new(WellKnownUsers.ThirdExplorer, "Zima", 5000, new BudgetPeriod(today.AddDays(-10), today.AddDays(10)));
        ThirdExplorerNearlySpentPlan = new(WellKnownUsers.ThirdExplorer, "Vikend", 2500, new BudgetPeriod(today.AddDays(-1), today.AddDays(1)));
        ThirdExplorerHalfSpentPlan = new(WellKnownUsers.ThirdExplorer, "Mesec", 4000, new BudgetPeriod(today.AddDays(-3), today.AddDays(3)));
        ThirdExplorerPastPlan = new(WellKnownUsers.ThirdExplorer, "Leto", 1000, new BudgetPeriod(today.AddDays(-100), today.AddDays(-50)));
        ThirdExplorerUpcomingPlan = new(WellKnownUsers.ThirdExplorer, "Proleće", 1000, new BudgetPeriod(today.AddDays(10), today.AddDays(40)));
        SecondExplorerPlan = new(WellKnownUsers.SecondExplorer, "Godina", 3000, new BudgetPeriod(today.AddDays(-10), today.AddDays(100)));
    }

    public static BudgetPlan[] All => [ThirdExplorerRoomyPlan, ThirdExplorerNearlySpentPlan, ThirdExplorerHalfSpentPlan, ThirdExplorerPastPlan, ThirdExplorerUpcomingPlan, SecondExplorerPlan];
}
