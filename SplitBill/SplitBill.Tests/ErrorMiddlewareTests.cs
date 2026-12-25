using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using SplitBill.Api.Middleware;
using SplitBill.Business.Exceptions;
using SplitBill.Data.Storage;

namespace SplitBill.Tests;

public class ErrorMiddlewareTests
{
    [Fact]
    public async Task Forbidden_Returns403()
    {
        await CheckStatus(new ForbiddenException("no access"), 403);
    }

    [Fact]
    public async Task RequestTooLarge_Returns413()
    {
        await CheckStatus(new BadHttpRequestException("Request body too large.", 413), 413);
    }

    [Fact]
    public async Task FormLimitExceeded_Returns413()
    {
        await CheckStatus(new InvalidDataException("Multipart body length limit exceeded."), 413);
    }

    [Fact]
    public async Task StorageUnavailable_Returns503()
    {
        await CheckStatus(new StorageUnavailableException("storage error"), 503);
    }

    [Fact]
    public async Task UnknownError_Returns500_WithoutDetails()
    {
        string body = await CheckStatus(new InvalidOperationException("secret details"), 500);

        Assert.DoesNotContain("secret details", body);
    }

    private static async Task<string> CheckStatus(Exception exception, int expectedStatus)
    {
        var middleware = new ErrorMiddleware(_ => throw exception, NullLogger<ErrorMiddleware>.Instance);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        string body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        using JsonDocument json = JsonDocument.Parse(body);

        Assert.Equal(expectedStatus, context.Response.StatusCode);
        Assert.Equal(expectedStatus, json.RootElement.GetProperty("status").GetInt32());
        Assert.StartsWith("application/problem+json", context.Response.ContentType);
        return body;
    }
}
