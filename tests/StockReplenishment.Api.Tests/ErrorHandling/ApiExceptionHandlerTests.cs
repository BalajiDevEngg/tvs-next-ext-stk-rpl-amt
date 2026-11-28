using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StockReplenishment.Api.Domain;
using StockReplenishment.Api.ErrorHandling;
using StockReplenishment.Api.Services;

namespace StockReplenishment.Api.Tests.ErrorHandling;

[TestFixture]
public sealed class ApiExceptionHandlerTests
{
    [TestCaseSource(nameof(MappedExceptions))]
    public async Task TryHandleAsync_KnownException_WritesProblemDetails(Exception exception, int expectedStatus)
    {
        var (handled, response) = await HandleAsync(exception);

        using var body = await JsonDocument.ParseAsync(response.Body);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(handled, Is.True);
            Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
            Assert.That(body.RootElement.GetProperty("status").GetInt32(), Is.EqualTo(expectedStatus));
        }
    }

    [Test]
    public async Task TryHandleAsync_ValidationException_ReturnsFieldErrors()
    {
        var (_, response) = await HandleAsync(new DomainValidationException("Lines", "Each article can only appear once per request."));

        using var body = await JsonDocument.ParseAsync(response.Body);
        var errors = body.RootElement.GetProperty("errors").GetProperty("Lines");

        Assert.That(errors[0].GetString(), Is.EqualTo("Each article can only appear once per request."));
    }

    [Test]
    public async Task TryHandleAsync_UnexpectedException_IsLeftToDefaultHandler()
    {
        var (handled, _) = await HandleAsync(new InvalidOperationException("Boom"));

        Assert.That(handled, Is.False);
    }

    private static IEnumerable<TestCaseData> MappedExceptions()
    {
        yield return new TestCaseData(new NotFoundException("Missing"), StatusCodes.Status404NotFound);
        yield return new TestCaseData(new InvalidRequestStateException("Wrong state"), StatusCodes.Status409Conflict);
        yield return new TestCaseData(new DbUpdateConcurrencyException("Conflict"), StatusCodes.Status409Conflict);
        yield return new TestCaseData(new DomainValidationException("Lines", "Invalid"), StatusCodes.Status400BadRequest);
    }

    private static async Task<(bool Handled, HttpResponse Response)> HandleAsync(Exception exception)
    {
        var services = new ServiceCollection().AddOptions().AddProblemDetails().BuildServiceProvider();
        var handler = new ApiExceptionHandler(services.GetRequiredService<IProblemDetailsService>());
        var httpContext = new DefaultHttpContext { RequestServices = services };
        httpContext.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        httpContext.Response.Body.Position = 0;
        return (handled, httpContext.Response);
    }
}
