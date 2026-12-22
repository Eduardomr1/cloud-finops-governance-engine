using FinOpsCore.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace FinOpsCore.UnitTests;

public sealed class CorrelationIdMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WhenCorrelationIdHeaderIsPresent_PreservesHeaderAndSetsTraceIdentifierAndScope()
    {
        const string expectedCorrelationId = "corr-finops-12345";
        var logger = new CapturingLogger<CorrelationIdMiddleware>();
        var nextCalled = false;
        string? traceIdInsideNext = null;

        var middleware = new CorrelationIdMiddleware(
            context =>
            {
                nextCalled = true;
                traceIdInsideNext = context.TraceIdentifier;
                return Task.CompletedTask;
            },
            logger);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = expectedCorrelationId;

        await middleware.InvokeAsync(httpContext);

        Assert.True(nextCalled);
        Assert.Equal(expectedCorrelationId, traceIdInsideNext);
        Assert.Equal(expectedCorrelationId, httpContext.TraceIdentifier);
        Assert.Equal(expectedCorrelationId, httpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString());

        var scope = Assert.Single(logger.Scopes);
        Assert.True(scope.TryGetValue("CorrelationId", out var scopeValue));
        Assert.Equal(expectedCorrelationId, scopeValue);
        Assert.True(logger.ScopeDisposed);
    }

    [Fact]
    public async Task InvokeAsync_WhenCorrelationIdHeaderIsAbsent_GeneratesGuidInNFormat()
    {
        var logger = new CapturingLogger<CorrelationIdMiddleware>();
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask, logger);
        var httpContext = new DefaultHttpContext();

        await middleware.InvokeAsync(httpContext);

        var generatedId = httpContext.TraceIdentifier;
        Assert.False(string.IsNullOrWhiteSpace(generatedId));
        Assert.Equal(32, generatedId.Length);
        Assert.True(Guid.TryParseExact(generatedId, "N", out _));
        Assert.Equal(generatedId, httpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString());

        var scope = Assert.Single(logger.Scopes);
        Assert.True(scope.TryGetValue("CorrelationId", out var scopeValue));
        Assert.Equal(generatedId, scopeValue);
        Assert.True(logger.ScopeDisposed);
    }

    [Fact]
    public async Task InvokeAsync_WhenCorrelationIdHeaderIsWhitespace_GeneratesGuidInNFormat()
    {
        var logger = new CapturingLogger<CorrelationIdMiddleware>();
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask, logger);
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = "   ";

        await middleware.InvokeAsync(httpContext);

        var generatedId = httpContext.TraceIdentifier;
        Assert.Equal(32, generatedId.Length);
        Assert.True(Guid.TryParseExact(generatedId, "N", out _));
        Assert.Equal(generatedId, httpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString());
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<IReadOnlyDictionary<string, object>> Scopes { get; } = [];

        public bool ScopeDisposed { get; private set; }

        public IDisposable BeginScope<TState>(TState state) where TState : notnull
        {
            if (state is IEnumerable<KeyValuePair<string, object>> pairs)
            {
                Scopes.Add(pairs.ToDictionary(static kvp => kvp.Key, static kvp => kvp.Value, StringComparer.Ordinal));
            }

            return new CallbackDisposable(() => ScopeDisposed = true);
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
        }

        private sealed class CallbackDisposable(Action onDispose) : IDisposable
        {
            public void Dispose() => onDispose();
        }
    }
}
