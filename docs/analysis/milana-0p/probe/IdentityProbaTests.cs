using System.Diagnostics;
using System.Net.Http.Json;
using Identity.Core.DTOs;
using Identity.Tests.Integration.Seeds;
using Xunit;
using Xunit.Abstractions;

namespace Identity.Tests.Integration;

public class ProbaTests : BaseIntegrationTest
{
    private readonly ITestOutputHelper _out;
    public ProbaTests(IdentityApiFactory factory, ITestOutputHelper output) : base(factory) { _out = output; }

    [Fact]
    public async Task Unlimited_guessing()
    {
        var client = Factory.CreateClient();
        var wrong = new List<int>();
        var sw = Stopwatch.StartNew();
        for (var i = 0; i < 100; i++) wrong.Add((int)(await client.PostAsJsonAsync("/api/identity/login", new LoginDto(UserSeed.Explorer.Email!, $"Wrong{i}!a"))).StatusCode);
        var time = sw.ElapsedMilliseconds;
        var right = await client.PostAsJsonAsync("/api/identity/login", new LoginDto(UserSeed.Explorer.Email!, UserSeed.Password));
        _out.WriteLine($"PROBA login wrong={string.Join(",", wrong.Distinct())} x{wrong.Count} in {time}ms, then right={(int)right.StatusCode}");
    }
}
