using System.Net.Http.Json;
using Xunit;
using Xunit.Abstractions;

namespace Identity.Tests.Integration;

// Proba: 50 pogrešnih lozinki, pa tačna. Bez zaključavanja naloga tačna prolazi (200).
public class LoginPoc : BaseIntegrationTest
{
    private readonly ITestOutputHelper _output;
    public LoginPoc(IdentityApiFactory factory, ITestOutputHelper output) : base(factory) { _output = output; }

    [Fact]
    public async Task Guessing()
    {
        var client = Factory.CreateClient();
        var register = await client.PostAsJsonAsync("/api/identity/register", new { email = "poc@test.com", password = "Poc-Pass1" });
        var codes = new List<int>();
        for (var i = 0; i < 50; i++)
            codes.Add((int)(await client.PostAsJsonAsync("/api/identity/login", new { email = "poc@test.com", password = $"Wrong{i}!" })).StatusCode);
        var right = await client.PostAsJsonAsync("/api/identity/login", new { email = "poc@test.com", password = "Poc-Pass1" });
        _output.WriteLine($"register {(int)register.StatusCode}; 50 wrong: {string.Join(",", codes.Distinct())}; then right: {(int)right.StatusCode}");
    }
}
