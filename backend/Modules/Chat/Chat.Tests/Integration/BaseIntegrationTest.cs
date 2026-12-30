using System.Text.Json;
using System.Text.Json.Serialization;
using Chat.Application.ChatRooms;
using Chat.Infrastructure.Persistence;
using Chat.Tests.Integration.Seeds;
using Identity.Tests.Integration.Seeds;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Chat.Tests.Integration;

public sealed class ChatApiFactory : ExplorerApiFactory
{
    public FakeChatDelivery Delivery { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.AddSingleton<IChatDelivery>(Delivery));
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<ChatApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly ChatApiFactory Factory;

    protected BaseIntegrationTest(ChatApiFactory factory)
    {
        Factory = factory;
        IdentityReseed.Apply(Factory);
        SocialReseed.Apply(Factory);
        Factory.Reseed<ChatDbContext>(ChatSeed.All);
    }
}
