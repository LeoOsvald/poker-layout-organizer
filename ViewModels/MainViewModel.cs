using System.Collections.ObjectModel;
using System.Windows;
using PokerLayoutPro.Configuration;
using PokerLayoutPro.Core;
using PokerLayoutPro.Models;

namespace PokerLayoutPro.ViewModels;

public sealed class TableRowViewModel
{
    public TableRowViewModel(PokerTableWindow table)
    {
        Handle = $"0x{table.Handle:X}";
        Title = table.Title;
        Site = table.SiteDisplayName;
        Monitor = table.MonitorName;
        Position = $"{table.X}, {table.Y}";
        Size = $"{table.Width} × {table.Height}";
        Status = table.IsVisible ? "Visível" : "Oculta";
    }

    public string Handle { get; }
    public string Title { get; }
    public string Site { get; }
    public string Monitor { get; }
    public string Position { get; }
    public string Size { get; }
    public string Status { get; }
}

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly IWindowScanner _scanner;
    private readonly IAutomaticWindowOrganizer _automaticOrganizer;
    private readonly IMonitorService _monitorService;
    private readonly ISettingsStore _settingsStore;
    private readonly ILayoutRepository _layoutRepository;
    private readonly IFileLogger _logger;
    private AppState _state = DefaultDataFactory.CreateState();
    private LayoutDefinition? _selectedLayout;
    private string _statusMessage = "Pronto para escanear as mesas.";
    private bool _isBusy;
    private int _tableCount;
    private int _visibleMonitorCount;
    private DateTime _lastScan = DateTime.MinValue;
    private string _customSlotCountText = "4";

    public MainViewModel(
        IWindowScanner scanner,
        IAutomaticWindowOrganizer automaticOrganizer,
        IMonitorService monitorService,
        ISettingsStore settingsStore,
        ILayoutRepository layoutRepository,
        IFileLogger logger)
    {
        _scanner = scanner;
        _automaticOrganizer = automaticOrganizer;
        _monitorService = monitorService;
        _settingsStore = settingsStore;
        _layoutRepository = layoutRepository;
        _logger = logger;

        ScanCommand = new AsyncRelayCommand(_ => ScanAsync());
        DiagnosticCommand = new AsyncRelayCommand(_ => DiagnoseAsync());
        SaveCommand = new AsyncRelayCommand(_ => SaveAsync());
        NewLayoutCommand = new RelayCommand(_ => NewLayout());
        DuplicateLayoutCommand = new RelayCommand(_ => DuplicateLayout(), _ => SelectedLayout is not null);
        DeleteLayoutCommand = new RelayCommand(_ => DeleteLayout(), _ => SelectedLayout is not null && Layouts.Count > 0);
        ApplyCustomSlotCountCommand = new RelayCommand(_ => ApplyCustomSlotCount(), _ => SelectedLayout is not null);
    }

    public ObservableCollection<TableRowViewModel> Tables { get; } = [];
    public ObservableCollection<LayoutDefinition> Layouts { get; } = [];
    public ObservableCollection<MonitorInfo> Monitors { get; } = [];

    public AsyncRelayCommand ScanCommand { get; }
    public AsyncRelayCommand DiagnosticCommand { get; }
    public AsyncRelayCommand SaveCommand { get; }
    public RelayCommand NewLayoutCommand { get; }
    public RelayCommand DuplicateLayoutCommand { get; }
    public RelayCommand DeleteLayoutCommand { get; }
    public RelayCommand ApplyCustomSlotCountCommand { get; }

    public UserSettings Settings => _state.Settings;
    public LayoutDefinition? SelectedLayout
    {
        get => _selectedLayout;
        set
        {
            if (SetProperty(ref _selectedLayout, value))
            {
                _state.Settings.ActiveLayoutId = value?.Id ?? string.Empty;
                _automaticOrganizer.SetLayout(value);
                if (value is not null)
                {
                    CustomSlotCountText = (value.Slots.Count > 0 ? value.Slots.Count : 0).ToString();
                }
                ApplyCustomSlotCountCommand.RaiseCanExecuteChanged();
                    DuplicateLayoutCommand.RaiseCanExecuteChanged();
                DeleteLayoutCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public int TableCount { get => _tableCount; private set => SetProperty(ref _tableCount, value); }
    public int VisibleMonitorCount { get => _visibleMonitorCount; private set => SetProperty(ref _visibleMonitorCount, value); }
    public string LastScanText => _lastScan == DateTime.MinValue ? "Nunca" : _lastScan.ToLocalTime().ToString("HH:mm:ss");

    public string CustomSlotCountText
    {
        get => _customSlotCountText;
        set => SetProperty(ref _customSlotCountText, value);
    }

    public int CustomSlotCount => SelectedLayout?.Slots.Count ?? 0;

    public async Task InitializeAsync()
    {
        _state = await _settingsStore.LoadAsync();
        var savedLayouts = (await _layoutRepository.LoadAsync())
            .Where(layout => !IsLegacyBuiltInLayout(layout))
            .ToList();
        _state.Layouts = savedLayouts;
        Layouts.Clear();
        foreach (var layout in _state.Layouts) Layouts.Add(layout);
        RefreshMonitors();
        SelectedLayout = Layouts.FirstOrDefault(layout => layout.Id == _state.Settings.ActiveLayoutId) ?? Layouts.FirstOrDefault();
        _automaticOrganizer.SetLayout(SelectedLayout);
        _scanner.TablesChanged += OnTablesChanged;
        OnTablesChanged(this, _scanner.CurrentTables);
        StatusMessage = "Scanner pronto. Clique em Escanear ou aguarde a atualização automática.";
    }

    private static bool IsLegacyBuiltInLayout(LayoutDefinition layout)
    {
        return layout.Id is "grid-4" or "grid-6" or "grid-8" or "grid-9" or "grid-12" or "grid-16" or "stack" or "cascade" or "custom-demo";
    }

    public void StartScanner()
    {
        _automaticOrganizer.Start();
        if (_scanner is Services.WindowScanner scanner)
        {
            scanner.Start(Settings.ScannerIntervalMs);
        }
    }

    private void OnTablesChanged(object? sender, IReadOnlyList<PokerTableWindow> tables)
    {
        void Update()
        {
            Tables.Clear();
            foreach (var table in tables) Tables.Add(new TableRowViewModel(table));
            TableCount = tables.Count;
            _lastScan = DateTime.UtcNow;
            OnPropertyChanged(nameof(LastScanText));
            StatusMessage = tables.Count > 0
                ? $"{tables.Count} mesa(s) detectada(s). Organização automática ativa."
                : "Nenhuma mesa detectada. A organização automática está aguardando novas janelas.";
        }

        if (Application.Current?.Dispatcher.CheckAccess() == true) Update();
        else Application.Current?.Dispatcher.Invoke(Update);
    }

    private void RefreshMonitors()
    {
        Monitors.Clear();
        foreach (var monitor in _monitorService.GetMonitors()) Monitors.Add(monitor);
        VisibleMonitorCount = Monitors.Count;
    }

    private async Task DiagnoseAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var path = await _scanner.WriteDiagnosticsAsync();
            StatusMessage = $"Diagnóstico salvo em: {path}";
        }
        catch (Exception exception)
        {
            _logger.Error("Erro ao gravar diagnóstico de janelas.", exception);
            StatusMessage = "Não foi possível gravar o diagnóstico; consulte os logs.";
        }
        finally { IsBusy = false; }
    }

    private async Task ScanAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await _scanner.ScanAsync();
            RefreshMonitors();
            StatusMessage = "Scanner atualizado.";
        }
        catch (Exception exception)
        {
            _logger.Error("Erro ao executar o scan manual.", exception);
            StatusMessage = "Não foi possível atualizar o scanner.";
        }
        finally { IsBusy = false; }
    }

    private void NewLayout()
    {
        var layout = new LayoutDefinition { Name = $"Layout {Layouts.Count + 1}", Slots = [] };
        Layouts.Add(layout);
        SelectedLayout = layout;
        StatusMessage = "Novo layout criado. Ajuste as propriedades e salve.";
    }

    private void DuplicateLayout()
    {
        if (SelectedLayout is null) return;
        var clone = SelectedLayout.Clone();
        clone.Id = Guid.NewGuid().ToString("N");
        clone.Name += " — cópia";
        Layouts.Add(clone);
        SelectedLayout = clone;
        StatusMessage = "Layout duplicado.";
    }

    private void DeleteLayout()
    {
        if (SelectedLayout is null || Layouts.Count == 0) return;
        var index = Layouts.IndexOf(SelectedLayout);
        Layouts.Remove(SelectedLayout);
        SelectedLayout = Layouts.ElementAtOrDefault(Math.Clamp(index - 1, 0, Math.Max(0, Layouts.Count - 1)));
        StatusMessage = Layouts.Count == 0 ? "Layout excluído. Crie um novo layout para começar." : "Layout excluído.";
    }

    private int ReadCustomSlotCount()
    {
        return int.TryParse(CustomSlotCountText, out var count) ? Math.Clamp(count, 1, 64) : 1;
    }

    private MonitorInfo GetEditorMonitor()
    {
        if (Monitors.Count == 0)
        {
            return new MonitorInfo { Index = 0, Name = "Monitor padrão", Left = 0, Top = 0, Width = 1920, Height = 1080, IsPrimary = true };
        }

        return Monitors.ElementAtOrDefault(Math.Clamp(SelectedLayout?.Monitor ?? 0, 0, Monitors.Count - 1)) ?? Monitors[0];
    }

    private void ApplyCustomSlotCount()
    {
        if (SelectedLayout is null) return;

        var count = ReadCustomSlotCount();
        var monitor = GetEditorMonitor();
        while (SelectedLayout.Slots.Count > count) SelectedLayout.Slots.RemoveAt(SelectedLayout.Slots.Count - 1);
        while (SelectedLayout.Slots.Count < count)
        {
            var index = SelectedLayout.Slots.Count;
            SelectedLayout.Slots.Add(new WindowSlot
            {
                X = monitor.Left + 24 + ((index % 2) * 24),
                Y = monitor.Top + 24 + ((index / 2) * 24),
                Width = Math.Max(320, monitor.Width / 2 - 36),
                Height = Math.Max(240, monitor.Height / 2 - 36)
            });
        }

        CustomSlotCountText = count.ToString();
        OnPropertyChanged(nameof(SelectedLayout));
        OnPropertyChanged(nameof(CustomSlotCount));
        StatusMessage = $"Layout personalizado preparado com {count} slot(s). Arraste as mesas na prévia.";
    }

    public void NotifyCustomLayoutChanged(string message = "Alterações do layout visual ainda não foram salvas.")
    {
        OnPropertyChanged(nameof(SelectedLayout));
        OnPropertyChanged(nameof(CustomSlotCount));
        StatusMessage = message;
    }

    private async Task SaveAsync()
    {
        _state.Layouts = Layouts.ToList();
        await _settingsStore.SaveAsync(_state);
        await _layoutRepository.SaveAsync(Layouts);
        _automaticOrganizer.SetLayout(SelectedLayout);
        StatusMessage = "Configurações salvas. A organização automática usará o layout atualizado.";
    }

    public void Dispose()
    {
        _scanner.TablesChanged -= OnTablesChanged;
    }
}

