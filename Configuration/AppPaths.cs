namespace PokerLayoutPro.Configuration;

public sealed class AppPaths
{
    public AppPaths(bool portable = false)
    {
        var root = portable
            ? AppContext.BaseDirectory
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PokerLayoutPro");
        RootDirectory = root;
        StateFile = Path.Combine(root, "state.json");
        LayoutsFile = Path.Combine(root, "layouts.json");
        LogsDirectory = Path.Combine(root, "logs");
    }

    public string RootDirectory { get; }
    public string StateFile { get; }
    public string LayoutsFile { get; }
    public string LogsDirectory { get; }

    public void EnsureCreated()
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }
}

