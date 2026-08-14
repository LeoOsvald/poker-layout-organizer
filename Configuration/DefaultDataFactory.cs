using PokerLayoutPro.Models;

namespace PokerLayoutPro.Configuration;

public static class DefaultDataFactory
{
    public static AppState CreateState() => new()
    {
        Settings = new UserSettings
        {
            ActiveLayoutId = string.Empty
        },
        Layouts = []
    };
}

