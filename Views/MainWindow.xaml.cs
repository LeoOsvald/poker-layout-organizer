using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using PokerLayoutPro.Models;
using PokerLayoutPro.ViewModels;

namespace PokerLayoutPro.Views;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private double _scaleX = 1;
    private double _scaleY = 1;
    private MonitorInfo? _editorMonitor;
    private WindowSlot? _selectedSlot;
    private WindowSlot? _dragSlot;

    public WindowSlot? SelectedEditorSlot
    {
        get => _selectedSlot;
        private set
        {
            if (ReferenceEquals(_selectedSlot, value)) return;
            _selectedSlot = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedEditorSlot)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private Border? _dragElement;
    private Point _dragStart;
    private int _dragOriginalX;
    private int _dragOriginalY;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            ApplySettings();
            Dispatcher.BeginInvoke(new Action(RefreshLayoutCanvas), DispatcherPriority.Loaded);
        };
        DataContextChanged += (_, _) =>
        {
            ApplySettings();
            Dispatcher.BeginInvoke(new Action(RefreshLayoutCanvas), DispatcherPriority.Loaded);
        };
    }

    private void ApplySettings()
    {
        if (DataContext is MainViewModel viewModel)
        {
            Topmost = viewModel.Settings.AlwaysOnTop;
        }
    }

    private void LayoutSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectedEditorSlot = null;
        Dispatcher.BeginInvoke(new Action(RefreshLayoutCanvas), DispatcherPriority.Loaded);
    }

    private void LayoutCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => RefreshLayoutCanvas();

    private void RefreshLayoutCanvas()
    {
        if (!IsInitialized || LayoutCanvas is null || DataContext is not MainViewModel viewModel || viewModel.SelectedLayout is null)
        {
            return;
        }

        var layout = viewModel.SelectedLayout;
        _editorMonitor = viewModel.Monitors.ElementAtOrDefault(Math.Clamp(layout.Monitor, 0, Math.Max(0, viewModel.Monitors.Count - 1)))
            ?? new MonitorInfo { Name = "Monitor padrão", Width = 1920, Height = 1080, Left = 0, Top = 0, IsPrimary = true };

        var width = Math.Max(1, LayoutCanvas.ActualWidth);
        var height = Math.Max(1, LayoutCanvas.ActualHeight);
        _scaleX = width / Math.Max(1, _editorMonitor.Width);
        _scaleY = height / Math.Max(1, _editorMonitor.Height);

        LayoutCanvas.Children.Clear();
        EditorMonitorText.Text = $"{_editorMonitor.Name} • {_editorMonitor.Width}×{_editorMonitor.Height} • {_editorMonitor.Left},{_editorMonitor.Top}";

        var slots = layout.Slots.Where(slot => slot.IsEnabled).ToList();

        EditorSlotCountText.Text = $"{slots.Count} mesa(s) na prévia";
        for (var index = 0; index < slots.Count; index++)
        {
            AddSlotVisual(slots[index], index);
        }
    }

    private void AddSlotVisual(WindowSlot slot, int index)
    {
        var host = new Grid
        {
            Tag = slot,
            Background = Brushes.Transparent
        };

        var border = new Border
        {
            Tag = slot,
            Background = new SolidColorBrush(Color.FromArgb(220, 57, 194, 113)),
            BorderBrush = ReferenceEquals(_selectedSlot, slot) ? new SolidColorBrush(Color.FromRgb(255, 214, 92)) : new SolidColorBrush(Color.FromRgb(92, 235, 154)),
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(5),
            Child = host,
            Cursor = Cursors.SizeAll
        };

        var header = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(215, 22, 52, 72)),
            Padding = new Thickness(5, 2, 5, 2),
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var headerGrid = new Grid();
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerGrid.Children.Add(new TextBlock
        {
            Text = $"MESA {index + 1}",
            Foreground = Brushes.White,
            FontWeight = FontWeights.SemiBold,
            FontSize = 10,
            VerticalAlignment = VerticalAlignment.Center
        });
        var deleteButton = new Button
        {
            Content = "×",
            Tag = slot,
            Width = 22,
            Height = 22,
            Padding = new Thickness(0),
            Margin = new Thickness(4, 0, 0, 0),
            Background = new SolidColorBrush(Color.FromRgb(143, 35, 56)),
            Foreground = Brushes.White,
            BorderBrush = Brushes.Transparent,
            ToolTip = "Excluir mesa"
        };
        deleteButton.Click += DeleteSlotVisualButton_Click;
        Grid.SetColumn(deleteButton, 1);
        headerGrid.Children.Add(deleteButton);
        header.Child = headerGrid;
        host.Children.Add(header);

        var positionGrid = new Grid
        {
            Margin = new Thickness(6, 30, 6, 20),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        for (var column = 0; column < 4; column++)
        {
            positionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }
        AddGeometryField(positionGrid, slot, "X", 0, () => slot.X, value => slot.X = value, false);
        AddGeometryField(positionGrid, slot, "Y", 1, () => slot.Y, value => slot.Y = value, false);
        AddGeometryField(positionGrid, slot, "Largura", 2, () => slot.Width, value => slot.Width = value, true);
        AddGeometryField(positionGrid, slot, "Altura", 3, () => slot.Height, value => slot.Height = value, true);
        host.Children.Add(positionGrid);

        var lockBox = new CheckBox
        {
            Content = "Bloquear dimensões",
            DataContext = slot,
            IsChecked = slot.LockDimensions,
            Foreground = Brushes.White,
            FontSize = 9,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 4),
            ToolTip = "Bloquear largura e altura"
        };
        lockBox.Checked += (_, _) => { slot.LockDimensions = true; NotifySlotChanged("Dimensões bloqueadas."); RefreshLayoutCanvas(); };
        lockBox.Unchecked += (_, _) => { slot.LockDimensions = false; NotifySlotChanged("Dimensões desbloqueadas."); RefreshLayoutCanvas(); };
        host.Children.Add(lockBox);

        host.Children.Add(CreateDuplicateButton(slot, "Up", "▲", VerticalAlignment.Top, HorizontalAlignment.Center));
        host.Children.Add(CreateDuplicateButton(slot, "Left", "◀", VerticalAlignment.Center, HorizontalAlignment.Left));
        host.Children.Add(CreateDuplicateButton(slot, "Right", "▶", VerticalAlignment.Center, HorizontalAlignment.Right));
        host.Children.Add(CreateDuplicateButton(slot, "Down", "▼", VerticalAlignment.Bottom, HorizontalAlignment.Center));

        var handle = new Thumb
        {
            Tag = border,
            DataContext = slot,
            Width = 14,
            Height = 14,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = new SolidColorBrush(Color.FromRgb(255, 214, 92)),
            Cursor = Cursors.SizeNWSE,
            ToolTip = "Arraste para redimensionar",
            IsEnabled = !slot.LockDimensions
        };
        handle.DragStarted += ResizeHandle_DragStarted;
        handle.DragDelta += ResizeHandle_DragDelta;
        handle.DragCompleted += ResizeHandle_DragCompleted;
        host.Children.Add(handle);

        border.MouseLeftButtonDown += Slot_MouseLeftButtonDown;
        border.MouseMove += Slot_MouseMove;
        border.MouseLeftButtonUp += Slot_MouseLeftButtonUp;

        LayoutCanvas.Children.Add(border);
        UpdateSlotVisual(border, slot);
    }

    private Button CreateDuplicateButton(WindowSlot slot, string direction, string glyph, VerticalAlignment vertical, HorizontalAlignment horizontal)
    {
        var button = new Button
        {
            Content = glyph,
            Tag = direction,
            DataContext = slot,
            Width = 25,
            Height = 25,
            Padding = new Thickness(0),
            Margin = new Thickness(2),
            VerticalAlignment = vertical,
            HorizontalAlignment = horizontal,
            Background = new SolidColorBrush(Color.FromArgb(210, 32, 107, 74)),
            Foreground = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(141, 255, 189)),
            FontSize = 13,
            ToolTip = $"Duplicar mesa {direction switch { "Up" => "acima", "Down" => "abaixo", "Left" => "à esquerda", _ => "à direita" }}"
        };
        button.Click += DuplicateInlineSlotButton_Click;
        return button;
    }

    private void AddGeometryField(Grid grid, WindowSlot slot, string label, int column, Func<int> getter, Action<int> setter, bool isDimension)
    {
        var panel = new StackPanel { Margin = new Thickness(column == 0 ? 1 : 3, 0, 1, 0) };
        panel.Children.Add(new TextBlock
        {
            Text = label,
            Foreground = Brushes.White,
            FontSize = 8,
            HorizontalAlignment = HorizontalAlignment.Center
        });
        var box = new TextBox
        {
            Text = getter().ToString(),
            DataContext = slot,
            Foreground = Brushes.White,
            Background = new SolidColorBrush(Color.FromArgb(235, 15, 31, 43)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(185, 255, 214)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(2),
            FontSize = 9,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            ToolTip = isDimension ? $"{label} da mesa" : $"Posição {label} da mesa"
        };
        box.LostFocus += (_, _) =>
        {
            if (!int.TryParse(box.Text, out var value))
            {
                box.Text = getter().ToString();
                return;
            }

            if (isDimension && slot.LockDimensions)
            {
                box.Text = getter().ToString();
                return;
            }

            setter(isDimension ? Math.Max(1, value) : value);
            NotifySlotChanged($"{label} atualizado. Salve o layout para manter a alteração.");
            RefreshLayoutCanvas();
        };
        panel.Children.Add(box);
        Grid.SetColumn(panel, column);
        grid.Children.Add(panel);
    }

    private void NotifySlotChanged(string message)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.NotifyCustomLayoutChanged(message);
        }
    }

    private void SelectInlineSlot(WindowSlot slot, Border border)
    {
        SelectedEditorSlot = slot;
        Panel.SetZIndex(border, 1000);
        foreach (var other in LayoutCanvas.Children.OfType<Border>().Where(item => !ReferenceEquals(item, border)))
        {
            Panel.SetZIndex(other, 0);
            other.BorderBrush = new SolidColorBrush(Color.FromRgb(92, 235, 154));
        }
        border.BorderBrush = new SolidColorBrush(Color.FromRgb(255, 214, 92));
    }

    private void DeleteSlotVisualButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is WindowSlot slot && DataContext is MainViewModel viewModel && viewModel.SelectedLayout is not null)
        {
            viewModel.SelectedLayout.Slots.Remove(slot);
            SelectedEditorSlot = null;
            viewModel.CustomSlotCountText = viewModel.SelectedLayout.Slots.Count.ToString();
            viewModel.NotifyCustomLayoutChanged("Mesa excluída. Salve o layout para manter a alteração.");
            RefreshLayoutCanvas();
            e.Handled = true;
        }
    }

    private void DuplicateInlineSlotButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.DataContext is not WindowSlot slot)
        {
            return;
        }

        SelectSlotForInlineCommand(slot);
        DuplicateSlotButton_Click(button, e);
        e.Handled = true;
    }

    private void SelectSlotForInlineCommand(WindowSlot slot)
    {
        SelectedEditorSlot = slot;
    }

    private void UpdateSlotVisual(Border border, WindowSlot slot)
    {
        if (_editorMonitor is null) return;

        var x = (slot.X - _editorMonitor.Left) * _scaleX;
        var y = (slot.Y - _editorMonitor.Top) * _scaleY;
        border.Width = Math.Max(4, slot.Width * _scaleX);
        border.Height = Math.Max(4, slot.Height * _scaleY);
        Canvas.SetLeft(border, x);
        Canvas.SetTop(border, y);
    }

    private void Slot_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border border || border.Tag is not WindowSlot slot || DataContext is not MainViewModel viewModel || viewModel.SelectedLayout is null)
        {
            return;
        }

        if (e.OriginalSource is Thumb or Button or CheckBox or TextBox)
        {
            return;
        }

        SelectInlineSlot(slot, border);
        _dragSlot = slot;
        _dragElement = border;
        _dragStart = e.GetPosition(LayoutCanvas);
        _dragOriginalX = slot.X;
        _dragOriginalY = slot.Y;
        Panel.SetZIndex(border, 1000);
        foreach (var other in LayoutCanvas.Children.OfType<Border>().Where(item => !ReferenceEquals(item, border)))
        {
            Panel.SetZIndex(other, 0);
            other.BorderBrush = new SolidColorBrush(Color.FromRgb(92, 235, 154));
        }
        border.BorderBrush = new SolidColorBrush(Color.FromRgb(255, 214, 92));
        border.CaptureMouse();
        e.Handled = true;
    }

    private void Slot_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragSlot is null || _dragElement is null || !_dragElement.IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed || _editorMonitor is null)
        {
            return;
        }

        var current = e.GetPosition(LayoutCanvas);
        var deltaX = (int)Math.Round((current.X - _dragStart.X) / Math.Max(0.01, _scaleX));
        var deltaY = (int)Math.Round((current.Y - _dragStart.Y) / Math.Max(0.01, _scaleY));
        _dragSlot.X = _dragOriginalX + deltaX;
        _dragSlot.Y = _dragOriginalY + deltaY;
        UpdateSlotVisual(_dragElement, _dragSlot);
    }

    private void Slot_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragElement is not null && _dragElement.IsMouseCaptured)
        {
            _dragElement.ReleaseMouseCapture();
        }

        if (DataContext is MainViewModel viewModel && _dragSlot is not null)
        {
            viewModel.NotifyCustomLayoutChanged("Mesa reposicionada. Salve o layout para manter a alteração.");
        }

        _dragSlot = null;
        _dragElement = null;
        e.Handled = true;
    }

    private void ResizeHandle_DragStarted(object sender, DragStartedEventArgs e)
    {
        if (sender is Thumb thumb && thumb.DataContext is WindowSlot slot)
        {
            SelectedEditorSlot = slot;
        }
    }

    private void ResizeHandle_DragDelta(object sender, DragDeltaEventArgs e)
    {
        if (sender is not Thumb thumb || thumb.DataContext is not WindowSlot slot || thumb.Tag is not Border border || _editorMonitor is null || slot.LockDimensions)
        {
            return;
        }

        slot.Width = Math.Max(1, slot.Width + (int)Math.Round(e.HorizontalChange / Math.Max(0.01, _scaleX)));
        slot.Height = Math.Max(1, slot.Height + (int)Math.Round(e.VerticalChange / Math.Max(0.01, _scaleY)));
        UpdateSlotVisual(border, slot);
    }

    private void ResizeHandle_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.NotifyCustomLayoutChanged("Mesa redimensionada. A posição pode sobrepor outras mesas; salve para manter a alteração.");
        }
    }

    private void AddSlotButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || viewModel.SelectedLayout is null) return;
        viewModel.CustomSlotCountText = (viewModel.SelectedLayout.Slots.Count + 1).ToString();
        viewModel.ApplyCustomSlotCountCommand.Execute(null);
        SelectedEditorSlot = null;
        RefreshLayoutCanvas();
    }

    private void RemoveSlotButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || viewModel.SelectedLayout is null || SelectedEditorSlot is null) return;
        viewModel.SelectedLayout.Slots.Remove(SelectedEditorSlot);
        SelectedEditorSlot = null;
        viewModel.CustomSlotCountText = Math.Max(0, viewModel.SelectedLayout.Slots.Count).ToString();
        viewModel.NotifyCustomLayoutChanged("Mesa removida da prévia. Salve o layout para manter a alteração.");
        RefreshLayoutCanvas();
    }

    private void DuplicateSlotButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || viewModel.SelectedLayout is null || SelectedEditorSlot is null || sender is not Button button)
        {
            return;
        }

        var direction = button.Tag?.ToString() ?? "Right";
        var source = SelectedEditorSlot;
        var clone = source.Clone();
        var gap = 16;
        switch (direction)
        {
            case "Left": clone.X = source.X - source.Width - gap; break;
            case "Right": clone.X = source.X + source.Width + gap; break;
            case "Up": clone.Y = source.Y - source.Height - gap; break;
            case "Down": clone.Y = source.Y + source.Height + gap; break;
        }

        viewModel.SelectedLayout.Slots.Add(clone);
        SelectedEditorSlot = clone;
        viewModel.CustomSlotCountText = viewModel.SelectedLayout.Slots.Count.ToString();
        viewModel.NotifyCustomLayoutChanged($"Mesa duplicada para {direction.ToLowerInvariant()}.");
        RefreshLayoutCanvas();
    }

    private void DeleteSelectedSlotButton_Click(object sender, RoutedEventArgs e)
    {
        RemoveSlotButton_Click(sender, e);
    }

    private void SlotGeometryBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel && SelectedEditorSlot is not null)
        {
            viewModel.NotifyCustomLayoutChanged("Posição ou dimensão atualizada. Salve o layout para manter a alteração.");
            RefreshLayoutCanvas();
        }
    }

    private void CustomSlotCountBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainViewModel viewModel) return;
        viewModel.ApplyCustomSlotCountCommand.Execute(null);
        RefreshLayoutCanvas();
        e.Handled = true;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            Topmost = viewModel.Settings.AlwaysOnTop;
        }
        base.OnClosing(e);
    }
}

