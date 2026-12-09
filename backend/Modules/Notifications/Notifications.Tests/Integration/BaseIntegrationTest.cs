using System.Text.Json;
using System.Text.Json.Serialization;
using Identity.Tests.Integration.Seeds;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Application.Notifications;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration;

public sealed class NotificationsApiFactory : ExplorerApiFactory
{
    public FakeNotificationDelivery Delivery { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.AddSingleton<INotificationDelivery>(Delivery));
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<NotificationsApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly NotificationsApiFactory Factory;

    protected BaseIntegrationTest(NotificationsApiFactory factory)
    {
        Factory = factory;
        IdentityReseed.Apply(Factory);
        PaymentReseed.Apply(Factory);
        Factory.Reseed<NotificationsDbContext>(NotificationsSeed.All);
    }
}
