using System.Collections.Concurrent;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace CustomerRegistration.Api.Tests.Support;

/// <summary>One captured log call: everything a log sink could have written.</summary>
public sealed record CapturedLog(
    string Category, LogLevel Level, EventId EventId, string Message,
    IReadOnlyList<KeyValuePair<string, string>> StateValues, IReadOnlyList<string> Scopes, string? Exception);

/// <summary>
/// Logger provider for tests. Keeps every message, structured state value, scope, and exception text
/// at every level and category (including Microsoft.EntityFrameworkCore and Npgsql).
/// Usage with WebApplicationFactory: <c>builder.UseLogCapture(capture)</c>.
/// </summary>
public sealed class LogCapture : ILoggerProvider, ISupportExternalScope
{
    private readonly ConcurrentQueue<CapturedLog> _entries = new();
    private IExternalScopeProvider _scopes = new LoggerExternalScopeProvider();

    public IReadOnlyCollection<CapturedLog> Entries => _entries.ToArray();

    public ILogger CreateLogger(string categoryName) => new CaptureLogger(categoryName, this);

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopes = scopeProvider;

    public void Dispose()
    {
    }

    /// <summary>Everything captured, flattened to one searchable text.</summary>
    public string AllText()
    {
        var text = new StringBuilder();
        foreach (var e in _entries)
        {
            text.Append(e.Category).Append(' ').Append(e.Message).Append('\n');
            foreach (var (key, value) in e.StateValues) text.Append(key).Append('=').Append(value).Append('\n');
            foreach (var scope in e.Scopes) text.Append(scope).Append('\n');
            if (e.Exception is not null) text.Append(e.Exception).Append('\n');
        }
        return text.ToString();
    }

    /// <summary>Returns the tokens that appear anywhere in the captured logs (case-insensitive).</summary>
    public IReadOnlyList<string> FindLeaks(IEnumerable<string> tokens)
    {
        var text = AllText();
        return tokens.Where(t => text.Contains(t, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private sealed class CaptureLogger(string category, LogCapture owner) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull =>
            owner._scopes.Push(state);

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var values = new List<KeyValuePair<string, string>>();
            if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                foreach (var (key, value) in pairs) values.Add(new(key, Convert.ToString(value) ?? ""));
            }

            var scopes = new List<string>();
            owner._scopes.ForEachScope((scope, list) =>
            {
                list.Add(Convert.ToString(scope) ?? "");
                if (scope is IEnumerable<KeyValuePair<string, object?>> scopePairs)
                {
                    foreach (var (key, value) in scopePairs) list.Add($"{key}={Convert.ToString(value)}");
                }
            }, scopes);

            owner._entries.Enqueue(new CapturedLog(
                category, logLevel, eventId, formatter(state, exception), values, scopes, exception?.ToString()));
        }
    }
}

public static class LogCaptureExtensions
{
    /// <summary>Adds the capture provider and lets it see every level and category.</summary>
    public static IWebHostBuilder UseLogCapture(this IWebHostBuilder builder, LogCapture capture) =>
        builder.ConfigureLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Trace);
            logging.AddProvider(capture);
            // A provider-specific rule beats the category rules in appsettings.
            logging.AddFilter<LogCapture>(category: null, level: LogLevel.Trace);
        });
}
