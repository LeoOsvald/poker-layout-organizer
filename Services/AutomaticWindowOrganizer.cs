using System.Text;
using PokerLayoutPro.Core;
using PokerLayoutPro.Models;

namespace PokerLayoutPro.Services;

public sealed class AutomaticWindowOrganizer : IAutomaticWindowOrganizer
{
    private readonly IWindowScanner _scanner;
    private readonly IWindowOrganizer _organizer;
    private readonly IFileLogger _logger;
    private readonly object _sync = new();
    private readonly SemaphoreSlim _arrangeGate = new(1, 1);
    private readonly CancellationTokenSource _cts = new();
    private LayoutDefinition? _layout;
    private string _lastSuccessfulSignature = string.Empty;
    private string _lastAttemptSignature = string.Empty;
    private DateTime _lastAttemptUtc = DateTime.MinValue;
    private bool _started;
    private bool _disposed;

    public AutomaticWindowOrganizer(IWindowScanner scanner, IWindowOrganizer organizer, IFileLogger logger)
    {
        _scanner = scanner;
        _organizer = organizer;
        _logger = logger;
    }

    public void Start()
    {
        IReadOnlyList<PokerTableWindow> currentTables;
        lock (_sync)
        {
            if (_disposed || _started)
            {
                return;
            }

            _started = true;
            _scanner.TablesChanged += OnTablesChanged;
            currentTables = _scanner.CurrentTables;
        }

        QueueArrangement(currentTables);
    }

    public void SetLayout(LayoutDefinition? layout)
    {
        IReadOnlyList<PokerTableWindow> currentTables;
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _layout = layout?.Clone();
            _lastSuccessfulSignature = string.Empty;
            _lastAttemptSignature = string.Empty;
            _lastAttemptUtc = DateTime.MinValue;
            currentTables = _scanner.CurrentTables;
        }

        QueueArrangement(currentTables);
    }

    private void OnTablesChanged(object? sender, IReadOnlyList<PokerTableWindow> tables)
    {
        QueueArrangement(tables);
    }

    private void QueueArrangement(IReadOnlyList<PokerTableWindow> tables)
    {
        LayoutDefinition? layout;
        string signature;
        lock (_sync)
        {
            if (_disposed || !_started || _layout is null)
            {
                return;
            }

            var enabledSlots = _layout.Slots.Where(slot => slot.IsEnabled && slot.Width > 0 && slot.Height > 0).ToList();
            var visibleTables = tables.Where(table => table.IsVisible && table.NativeHandle != 0).ToList();
            if (enabledSlots.Count == 0 || visibleTables.Count == 0)
            {
                return;
            }

            signature = BuildSignature(visibleTables, _layout, enabledSlots);
            if (signature == _lastSuccessfulSignature)
            {
                return;
            }

            // Se uma janela ainda estiver inicializando e a movimentação falhar,
            // tente novamente após uma pausa curta, mas nunca em cada ciclo de 500 ms.
            if (signature == _lastAttemptSignature && DateTime.UtcNow - _lastAttemptUtc < TimeSpan.FromSeconds(2))
            {
                return;
            }

            _lastAttemptSignature = signature;
            _lastAttemptUtc = DateTime.UtcNow;
            layout = _layout.Clone();
            tables = visibleTables.Select(table => table.Clone()).ToList();
        }

        _ = ArrangeSnapshotAsync(tables, layout, signature);
    }

    private async Task ArrangeSnapshotAsync(
        IReadOnlyList<PokerTableWindow> tables,
        LayoutDefinition layout,
        string signature)
    {
        try
        {
            await _arrangeGate.WaitAsync(_cts.Token);
            try
            {
                var moved = await _organizer.ArrangeAsync(tables, layout, _cts.Token);
                if (moved > 0)
                {
                    lock (_sync)
                    {
                        _lastSuccessfulSignature = signature;
                        _lastAttemptSignature = signature;
                        _lastAttemptUtc = DateTime.UtcNow;
                    }

                    _logger.Information($"Organização automática: {moved} mesa(s) posicionada(s) usando o layout '{layout.Name}'.");
                }
            }
            finally
            {
                _arrangeGate.Release();
            }
        }
        catch (OperationCanceledException) when (_cts.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _logger.Error("Erro na organização automática das mesas.", exception);
        }
    }

    private static string BuildSignature(
        IReadOnlyList<PokerTableWindow> tables,
        LayoutDefinition layout,
        IReadOnlyList<WindowSlot> enabledSlots)
    {
        var builder = new StringBuilder(layout.Id);
        builder.Append(':');
        foreach (var slot in enabledSlots)
        {
            builder.Append(slot.X).Append(',')
                .Append(slot.Y).Append(',')
                .Append(slot.Width).Append(',')
                .Append(slot.Height).Append(',')
                .Append(slot.IsEnabled).Append('|');
        }

        builder.Append(':');
        foreach (var table in tables.OrderBy(table => table.Handle))
        {
            builder.Append(table.Handle).Append('/')
                .Append(table.Site).Append('/')
                .Append(table.ProcessId).Append('|');
        }

        return builder.ToString();
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_started)
            {
                _scanner.TablesChanged -= OnTablesChanged;
            }
        }

        _cts.Cancel();
        _cts.Dispose();
        _arrangeGate.Dispose();
    }
}

