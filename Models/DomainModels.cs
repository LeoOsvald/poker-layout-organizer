using System.Text.Json.Serialization;

namespace PokerLayoutPro.Models;

public sealed class PokerTableWindow
{
    public long Handle { get; set; }
    public string Title { get; set; } = string.Empty;
    public int ProcessId { get; set; }
    public string ProcessName { get; set; } = string.Empty;
    public PokerSite Site { get; set; }
    public string SiteDisplayName => Site switch
    {
        PokerSite.PokerStars => "PokerStars",
        PokerSite.CoinPoker => "CoinPoker",
        PokerSite.GGPoker => "GGPoker",
        PokerSite.Wpn => "WPN",
        PokerSite.WptGlobal => "WPT Global",
        PokerSite.PartyPoker => "PartyPoker",
        PokerSite.Poker888 => "888poker",
        PokerSite.Winamax => "Winamax",
        PokerSite.Unibet => "Unibet",
        PokerSite.Ignition => "Ignition/Bodog",
        PokerSite.Other => "Outro site",
        _ => "Desconhecido"
    };
    public int MonitorIndex { get; set; }
    public string MonitorName { get; set; } = string.Empty;
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public WindowStateKind State { get; set; }
    public bool IsVisible { get; set; }
    public DateTime LastSeenUtc { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public nint NativeHandle => (nint)Handle;

    public PokerTableWindow Clone() => new()
    {
        Handle = Handle,
        Title = Title,
        ProcessId = ProcessId,
        ProcessName = ProcessName,
        Site = Site,
        MonitorIndex = MonitorIndex,
        MonitorName = MonitorName,
        X = X,
        Y = Y,
        Width = Width,
        Height = Height,
        State = State,
        IsVisible = IsVisible,
        LastSeenUtc = LastSeenUtc
    };
}

public sealed class MonitorInfo
{
    public int Index { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public int Left { get; set; }
    public int Top { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public bool IsPrimary { get; set; }
    public int Right => Left + Width;
    public int Bottom => Top + Height;

    public override string ToString() => $"Monitor {Index + 1} — {Width}×{Height}" + (IsPrimary ? " (principal)" : string.Empty);
}

public sealed class WindowSlot
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; } = 640;
    public int Height { get; set; } = 480;
    public bool IsEnabled { get; set; } = true;
    public bool LockDimensions { get; set; }

    public WindowSlot Clone() => new()
    {
        X = X,
        Y = Y,
        Width = Width,
        Height = Height,
        IsEnabled = IsEnabled,
        LockDimensions = LockDimensions
    };
}

public sealed class LayoutDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Novo layout";
    public int Monitor { get; set; }
    public List<WindowSlot> Slots { get; set; } = [];

    public LayoutDefinition Clone() => new()
    {
        Id = Id,
        Name = Name,
        Monitor = Monitor,
        Slots = Slots.Select(slot => slot.Clone()).ToList()
    };
}

public sealed class UserSettings
{
    public int ScannerIntervalMs { get; set; } = 500;
    public bool AlwaysOnTop { get; set; }
    public string ActiveLayoutId { get; set; } = string.Empty;
}

public sealed class AppState
{
    public UserSettings Settings { get; set; } = new();
    public List<LayoutDefinition> Layouts { get; set; } = [];
}

