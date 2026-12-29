using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Identity.Tests.Integration.Seeds;
using Positions.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Games.Tests.Integration;

public sealed class GamesApiFactory : ExplorerApiFactory;

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<GamesApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly GamesApiFactory Factory;

    protected BaseIntegrationTest(GamesApiFactory factory)
    {
        Factory = factory;
        IdentityReseed.Apply(Factory);
        PositionsReseed.Apply(Factory);
        SocialReseed.Apply(Factory);
        Factory.Reseed<GamesDbContext>(GamesSeed.All);
    }

    // The user's notifications as they read them from their inbox in the Notifications module. The inbox
    // is not reseeded between tests, so a test compares it before and after its action.
    protected async Task<List<ReceivedNotification>> NotificationsOfAsync(Guid userId)
    {
        var client = Factory.CreateClientFor(userId, "explorer");
        var inbox = await client.GetFromJsonAsync<PageResult<ReceivedNotification>>("/api/notifications/mine?pageSize=100", JsonOptions);
        return inbox!.Items;
    }

    protected sealed record ReceivedNotification(Guid Id, string Type, string Title, string Text, string? Link, bool IsRead);
}
