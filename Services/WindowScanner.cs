using System.Diagnostics;
using System.Text;
using PokerLayoutPro.Configuration;
using PokerLayoutPro.Core;
using PokerLayoutPro.Models;
using PokerLayoutPro.Native;

namespace PokerLayoutPro.Services;

public sealed class WindowScanner : IWindowScanner, IDisposable
{
    private readonly IReadOnlyList<IWindowProvider> _providers;
    private readonly IMonitorService _monitorService;
    private readonly IFileLogger _logger;
    private readonly AppPaths _paths;
    private readonly object _sync = new();
    private readonly Dictionary<nint, PokerTableWindow> _tables = [];
    private readonly CancellationTokenSource _cts = new();
    private Task? _loopTask;
    private int _intervalMs = 500;

    public WindowScanner(IEnumerable<IWindowProvider> providers, IMonitorService monitorService, IFileLogger logger, AppPaths paths)
    {
        _providers = providers.ToList();
        _monitorService = monitorService;
        _logger = logger;
        _paths = paths;
    }

    public IReadOnlyList<PokerTableWindow> CurrentTables
    {
        get
        {
            lock (_sync)
            {
                return _tables.Values.Select(table => table.Clone()).OrderBy(table => table.Title).ToList();
            }
        }
    }

    public event EventHandler<IReadOnlyList<PokerTableWindow>>? TablesChanged;

    public void Start(int intervalMs = 50)
    {
        _intervalMs = Math.Clamp(intervalMs, 100, 10_000);
        _loopTask ??= Task.Run(ScanLoopAsync);
    }

    public async Task<IReadOnlyList<PokerTableWindow>> ScanAsync(CancellationToken cancellationToken = default)
    {
        var snapshots = await Task.Run(() => EnumerateWindows(includeUtilityWindows: false), cancellationToken);
        var detected = new Dictionary<nint, PokerTableWindow>();

        foreach (var snapshot in snapshots)
        {
            if (IsPokerLayoutProWindow(snapshot))
            {
                continue;
            }

            var provider = _providers.FirstOrDefault(candidate => candidate.IsMatch(snapshot));
            if (provider is null)
            {
                continue;
            }

            var monitor = _monitorService.GetMonitorForWindow(snapshot.Handle);
            var table = new PokerTableWindow
            {
                Handle = snapshot.Handle,
                Title = snapshot.Title,
                ProcessId = snapshot.ProcessId,
                ProcessName = snapshot.ProcessName,
                Site = provider.Site,
                MonitorIndex = monitor?.Index ?? 0,
                MonitorName = monitor?.Name ?? "Desconhecido",
                X = snapshot.X,
                Y = snapshot.Y,
                Width = snapshot.Width,
                Height = snapshot.Height,
                State = snapshot.State,
                IsVisible = snapshot.IsVisible,
                LastSeenUtc = DateTime.UtcNow
            };
            detected[snapshot.Handle] = table;
        }

        lock (_sync)
        {
            foreach (var table in detected.Values)
            {
                if (!_tables.ContainsKey(table.NativeHandle))
                {
                    _logger.Information($"Mesa detectada: {table.Title} ({table.SiteDisplayName})");
                }
            }

            foreach (var removed in _tables.Keys.Except(detected.Keys).ToList())
            {
                if (_tables.TryGetValue(removed, out var table))
                {
                    _logger.Information($"Mesa removida do scanner: {table.Title}");
                }
            }

            _tables.Clear();
            foreach (var pair in detected)
            {
                _tables[pair.Key] = pair.Value;
            }
        }

        var result = CurrentTables;
        TablesChanged?.Invoke(this, result);
        return result;
    }

    public async Task<string> WriteDiagnosticsAsync(CancellationToken cancellationToken = default)
    {
        var snapshots = await Task.Run(() => EnumerateWindows(includeUtilityWindows: true), cancellationToken);
        _paths.EnsureCreated();
        var path = Path.Combine(_paths.LogsDirectory, $"scan-debug-{DateTime.Now:yyyy-MM-dd-HHmmss}.log");
        var builder = new StringBuilder();
        builder.AppendLine($"PokerLayout Pro — diagnóstico de janelas — {DateTime.Now:O}");
        builder.AppendLine($"Processo atual: {Environment.ProcessId}");
        builder.AppendLine($"Total enumerado: {snapshots.Count}");
        builder.AppendLine();

        foreach (var snapshot in snapshots.OrderBy(item => item.ProcessName).ThenBy(item => item.Title))
        {
            var matchingProviders = new List<string>();
            foreach (var provider in _providers)
            {
                try
                {
                    if (provider.IsMatch(snapshot))
                    {
                        matchingProviders.Add($"{provider.Site}");
                    }
                }
                catch (Exception exception)
                {
                    matchingProviders.Add($"erro:{provider.GetType().Name}:{exception.GetType().Name}");
                }
            }

            builder.AppendLine(
                $"Handle=0x{snapshot.Handle.ToInt64():X}; PID={snapshot.ProcessId}; "
                + $"Processo=\"{snapshot.ProcessName}\"; Classe=\"{snapshot.ClassName}\"; "
                + $"Dimensoes={snapshot.Width}x{snapshot.Height}; Posicao=({snapshot.X},{snapshot.Y}); "
                + $"Estado={snapshot.State}; Providers=[{string.Join(", ", matchingProviders)}]; "
                + $"Titulo=\"{snapshot.Title}\"");
        }

        await File.WriteAllTextAsync(path, builder.ToString(), Encoding.UTF8, cancellationToken);
        _logger.Information($"Diagnóstico de janelas salvo em: {path}");
        return path;
    }

    private async Task ScanLoopAsync()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(_intervalMs));
        try
        {
            await ScanAsync(_cts.Token);
            while (await timer.WaitForNextTickAsync(_cts.Token))
            {
                try
                {
                    await ScanAsync(_cts.Token);
                }
                catch (OperationCanceledException) when (_cts.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.Error("Falha durante a varredura de janelas.", exception);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            _logger.Error("Loop do scanner encerrado por erro.", exception);
        }
    }

    private static bool IsPokerLayoutProWindow(WindowSnapshot snapshot)
    {
        if (snapshot.ProcessId == Environment.ProcessId)
        {
            return true;
        }

        var process = snapshot.ProcessName.Trim().ToLowerInvariant();
        var title = snapshot.Title.Trim().ToLowerInvariant();
        var className = snapshot.ClassName.Trim().ToLowerInvariant();

        return process is "pokerlayoutpro" or "pokerlayoutpro.exe"
            || process.Contains("pokerlayoutpro", StringComparison.Ordinal)
            || title.Contains("pokerlayout pro", StringComparison.Ordinal)
            || title.Contains("pokerlayoutpro", StringComparison.Ordinal)
            || className.Contains("pokerlayoutpro", StringComparison.Ordinal);
    }

    private static IReadOnlyList<WindowSnapshot> EnumerateWindows(bool includeUtilityWindows)
    {
        var windows = new List<WindowSnapshot>();
        NativeMethods.EnumWindows((handle, _) =>
        {
            try
            {
                if (!NativeMethods.IsWindowVisible(handle))
                {
                    return true;
                }

                var titleBuilder = new StringBuilder(512);
                NativeMethods.GetWindowText(handle, titleBuilder, titleBuilder.Capacity);
                var title = titleBuilder.ToString().Trim();
                // O CoinPoker pode expor uma mesa sem texto no título; o provider
                // usa o processo e precisa receber essa janela para classificá-la.
                if (!includeUtilityWindows && title.Length == 0)
                {
                    return true;
                }

                var style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE).ToInt64();
                if (!includeUtilityWindows && (style & NativeMethods.WS_EX_TOOLWINDOW) != 0 && (style & NativeMethods.WS_EX_APPWINDOW) == 0)
                {
                    return true;
                }

                if (!NativeMethods.GetWindowRect(handle, out var rect))
                {
                    return true;
                }

                NativeMethods.GetWindowThreadProcessId(handle, out var processId);
                var processName = string.Empty;
                try
                {
                    processName = Process.GetProcessById((int)processId).ProcessName;
                }
                catch
                {
                }

                var state = NativeMethods.IsIconic(handle)
                    ? WindowStateKind.Minimized
                    : NativeMethods.IsZoomed(handle) ? WindowStateKind.Maximized : WindowStateKind.Normal;

                windows.Add(new WindowSnapshot(
                    handle,
                    title,
                    ReadClassName(handle),
                    processName,
                    (int)processId,
                    true,
                    state,
                    rect.Left,
                    rect.Top,
                    Math.Max(0, rect.Right - rect.Left),
                    Math.Max(0, rect.Bottom - rect.Top)));
            }
            catch
            {
                // A window may disappear while it is being inspected.
            }

            return true;
        }, 0);
        return windows;
    }

    private static string ReadClassName(nint handle)
    {
        var builder = new StringBuilder(256);
        NativeMethods.GetClassName(handle, builder, builder.Capacity);
        return builder.ToString();
    }

    public void Dispose()
    {
        _cts.Cancel();
        try { _loopTask?.Wait(TimeSpan.FromSeconds(1)); } catch { }
        _cts.Dispose();
    }
}

