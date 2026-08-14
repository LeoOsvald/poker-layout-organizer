using PokerLayoutPro.Models;

namespace PokerLayoutPro.Core;

public interface IFileLogger
{
    void Log(LogLevel level, string message, Exception? exception = null);
    void Information(string message);
    void Warning(string message);
    void Error(string message, Exception? exception = null);
}

public interface IWindowProvider
{
    PokerSite Site { get; }
    bool IsMatch(WindowSnapshot window);
}

public sealed record WindowSnapshot(
    nint Handle,
    string Title,
    string ClassName,
    string ProcessName,
    int ProcessId,
    bool IsVisible,
    WindowStateKind State,
    int X,
    int Y,
    int Width,
    int Height);

public interface IWindowScanner
{
    IReadOnlyList<PokerTableWindow> CurrentTables { get; }
    event EventHandler<IReadOnlyList<PokerTableWindow>>? TablesChanged;
    Task<IReadOnlyList<PokerTableWindow>> ScanAsync(CancellationToken cancellationToken = default);
    Task<string> WriteDiagnosticsAsync(CancellationToken cancellationToken = default);
}

public interface IMonitorService
{
    IReadOnlyList<MonitorInfo> GetMonitors();
    MonitorInfo? GetMonitorForWindow(nint handle);
}

public interface ILayoutRepository
{
    Task<IReadOnlyList<LayoutDefinition>> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(IEnumerable<LayoutDefinition> layouts, CancellationToken cancellationToken = default);
}

public interface ISettingsStore
{
    Task<AppState> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppState state, CancellationToken cancellationToken = default);
}

public interface IWindowOrganizer
{
    Task<int> ArrangeAsync(IEnumerable<PokerTableWindow> tables, LayoutDefinition layout, CancellationToken cancellationToken = default);
}

public interface IAutomaticWindowOrganizer : IDisposable
{
    void Start();
    void SetLayout(LayoutDefinition? layout);
}

