using System.Collections.Concurrent;
using PokerLayoutPro.Core;
using PokerLayoutPro.Models;

namespace PokerLayoutPro.Services;

public sealed class FileLogger : IFileLogger, IDisposable
{
    private readonly string _logDirectory;
    private readonly BlockingCollection<string> _queue = new();
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _writerTask;

    public FileLogger(string dataDirectory)
    {
        _logDirectory = Path.Combine(dataDirectory, "logs");
        Directory.CreateDirectory(_logDirectory);
        _writerTask = Task.Run(WriterLoopAsync);
    }

    public void Information(string message) => Log(LogLevel.Information, message);
    public void Warning(string message) => Log(LogLevel.Warning, message);
    public void Error(string message, Exception? exception = null) => Log(LogLevel.Error, message, exception);

    public void Log(LogLevel level, string message, Exception? exception = null)
    {
        var suffix = exception is null ? string.Empty : $" | {exception.GetType().Name}: {exception.Message}";
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level.ToString().ToUpperInvariant()}] {message}{suffix}";
        try
        {
            if (!_queue.IsAddingCompleted)
            {
                _queue.Add(line);
            }
        }
        catch
        {
            // Logging never propagates an exception to the application.
        }
    }

    private async Task WriterLoopAsync()
    {
        try
        {
            foreach (var line in _queue.GetConsumingEnumerable(_cts.Token))
            {
                var path = Path.Combine(_logDirectory, $"pokerlayout-{DateTime.Now:yyyy-MM-dd}.log");
                await File.AppendAllTextAsync(path, line + Environment.NewLine, _cts.Token);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        _queue.CompleteAdding();
        _cts.Cancel();
        try { _writerTask.Wait(TimeSpan.FromSeconds(1)); } catch { }
        _cts.Dispose();
        _queue.Dispose();
    }
}

