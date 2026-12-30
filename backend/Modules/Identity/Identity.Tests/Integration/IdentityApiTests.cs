using FluentAssertions;
using Identity.Contracts;
using Identity.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class IdentityApiTests : BaseIntegrationTest
{
    public IdentityApiTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorers_are_listed_with_their_email_and_administrators_are_not()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorers = await identityApi.GetExplorersAsync(1, 100);

        explorers.Items.Should().BeEquivalentTo(
            UserSeed.Explorers.Select(user => new ExplorerSummary(user.Id, user.Email!)));
        explorers.Items.Should().NotContain(explorer => explorer.UserId == UserSeed.Administrator.Id);
        explorers.TotalCount.Should().Be(UserSeed.Explorers.Length);
    }

    [Fact]
    public async Task A_page_holds_at_most_the_requested_number_of_explorers()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorers = await identityApi.GetExplorersAsync(2, 1);

        explorers.Items.Should().ContainSingle().Which.Should().Be(
            new ExplorerSummary(UserSeed.SecondExplorer.Id, UserSeed.SecondExplorer.Email!));
        explorers.TotalCount.Should().Be(UserSeed.Explorers.Length);
    }

    [Fact]
    public async Task Explorer_is_found_by_identifier()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorer = await identityApi.GetExplorerAsync(UserSeed.Explorer.Id);

        explorer.Should().Be(new ExplorerSummary(UserSeed.Explorer.Id, UserSeed.Explorer.Email!));
    }

    [Fact]
    public async Task Unknown_user_is_not_found()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorer = await identityApi.GetExplorerAsync(Guid.NewGuid());

        explorer.Should().BeNull();
    }

    [Fact]
    public async Task Explorer_is_found_by_email_regardless_of_letter_case()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorer = await identityApi.GetExplorerByEmailAsync("Explorer@Test.com");

        explorer.Should().Be(new ExplorerSummary(UserSeed.Explorer.Id, UserSeed.Explorer.Email!));
    }

    [Fact]
    public async Task Administrator_and_unknown_email_are_not_found_as_an_explorer()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var administrator = await identityApi.GetExplorerByEmailAsync(UserSeed.Administrator.Email!);
        var unknown = await identityApi.GetExplorerByEmailAsync("nobody@test.com");

        administrator.Should().BeNull();
        unknown.Should().BeNull();
    }

    [Fact]
    public async Task Search_by_part_of_the_email_before_the_at_sign_finds_every_matching_explorer()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorers = await identityApi.SearchExplorersByEmailAsync("Explorer");

        explorers.Should().BeEquivalentTo(
            UserSeed.Explorers.Select(user => new ExplorerSummary(user.Id, user.Email!)));
    }

    [Fact]
    public async Task Search_does_not_look_at_the_part_of_the_email_after_the_at_sign()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorers = await identityApi.SearchExplorersByEmailAsync("test");

        explorers.Should().BeEmpty();
    }

    [Fact]
    public async Task Search_does_not_find_administrators()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorers = await identityApi.SearchExplorersByEmailAsync("administrator");

        explorers.Should().BeEmpty();
    }

    [Fact]
    public async Task Administrator_is_not_found_as_an_explorer()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorer = await identityApi.GetExplorerAsync(UserSeed.Administrator.Id);

        explorer.Should().BeNull();
    }

    [Fact]
    public async Task Each_requested_explorer_is_found_once_with_their_email()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorers = await identityApi.GetExplorersByIdsAsync([UserSeed.Explorer.Id, UserSeed.SecondExplorer.Id]);

        explorers.Should().ContainSingle(explorer => explorer.UserId == UserSeed.Explorer.Id)
            .Which.Should().Be(new ExplorerSummary(UserSeed.Explorer.Id, UserSeed.Explorer.Email!));
        explorers.Should().ContainSingle(explorer => explorer.UserId == UserSeed.SecondExplorer.Id)
            .Which.Should().Be(new ExplorerSummary(UserSeed.SecondExplorer.Id, UserSeed.SecondExplorer.Email!));
    }

    [Fact]
    public async Task Administrator_and_unknown_user_are_skipped_among_requested_explorers()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorers = await identityApi.GetExplorersByIdsAsync(
            [UserSeed.Explorer.Id, UserSeed.Administrator.Id, Guid.NewGuid()]);

        explorers.Should().ContainSingle().Which.Should().Be(
            new ExplorerSummary(UserSeed.Explorer.Id, UserSeed.Explorer.Email!));
    }

    [Fact]
    public async Task Explorer_requested_twice_is_found_once()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorers = await identityApi.GetExplorersByIdsAsync([UserSeed.Explorer.Id, UserSeed.Explorer.Id]);

        explorers.Should().ContainSingle().Which.Should().Be(
            new ExplorerSummary(UserSeed.Explorer.Id, UserSeed.Explorer.Email!));
    }

    [Fact]
    public async Task Empty_list_of_users_finds_no_explorers()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var explorers = await identityApi.GetExplorersByIdsAsync([]);

        explorers.Should().BeEmpty();
    }

    [Fact]
    public async Task One_hundred_distinct_users_with_a_repeated_one_can_be_requested_at_once()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();
        List<Guid> userIds = [UserSeed.Explorer.Id, .. Enumerable.Range(0, 99).Select(_ => Guid.NewGuid()), UserSeed.Explorer.Id];

        var explorers = await identityApi.GetExplorersByIdsAsync(userIds);

        explorers.Should().ContainSingle().Which.Should().Be(
            new ExplorerSummary(UserSeed.Explorer.Id, UserSeed.Explorer.Email!));
    }

    [Fact]
    public async Task More_than_one_hundred_distinct_users_cannot_be_requested_at_once()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();
        var userIds = Enumerable.Range(0, 101).Select(_ => Guid.NewGuid()).ToList();

        var request = () => identityApi.GetExplorersByIdsAsync(userIds);

        await request.Should().ThrowAsync<ArgumentException>();
    }
}
