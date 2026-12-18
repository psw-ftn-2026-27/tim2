using Host.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Host.Tests.MiddlewareTests;

// Whether two simultaneous requests in an integration test collide on the concurrency token or
// one simply finds the purchase already refunded depends on timing, so the mapping of a lost race
// is tested here, with a request that fails the way the second of two colliding saves does.
public class ExceptionHandlingMiddlewareTests
{
    [Fact]
    public async Task Request_that_lost_a_race_to_change_the_same_row_is_answered_with_a_conflict()
    {
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new DbUpdateConcurrencyException(),
            NullLogger<ExceptionHandlingMiddleware>.Instance);
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
        };

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
    }
}
