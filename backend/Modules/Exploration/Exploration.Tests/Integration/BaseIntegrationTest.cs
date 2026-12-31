using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using Payment.Infrastructure.Persistence;
using Positions.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration;

public sealed class ExplorationApiFactory : ExplorerApiFactory;

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<ExplorationApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly ExplorationApiFactory Factory;

    protected BaseIntegrationTest(ExplorationApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<ExplorationDbContext>(ExplorationSeed.All);
        Factory.Reseed<PaymentDbContext>([.. TourPurchaseSeed.All, .. TourDiscountSeed.All]);
        PositionsReseed.Apply(Factory);
    }

    // The user's notifications as they read them from their inbox in the Notifications module. The inbox
    // is not reseeded between tests, so a test compares it before and after its action.
    protected async Task<List<ReceivedNotification>> NotificationsOfAsync(Guid userId)
    {
        var client = Factory.CreateClientFor(userId, "explorer");
        var inbox = await client.GetFromJsonAsync<PageResult<ReceivedNotification>>("/api/notifications/mine?pageSize=100", JsonOptions);
        return inbox!.Items;
    }

    protected sealed record ReceivedNotification(Guid Id, string Type, string Title, string Text, string? Link);
}
