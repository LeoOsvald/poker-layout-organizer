using PokerLayoutPro.Core;
using PokerLayoutPro.Models;

namespace PokerLayoutPro.Providers;

public abstract class WindowProviderBase : IWindowProvider
{
    protected abstract IReadOnlyCollection<string> ProcessTokens { get; }
    protected abstract IReadOnlyCollection<string> TitleTokens { get; }
    protected virtual IReadOnlyCollection<string> LobbyTokens =>
    [
        "lobby", "launcher", "cashier", "cash desk", "settings", "preferences",
        "main menu", "login", "sign in", "welcome", "store", "shop", "account",
        "poker client", "connection", "news", "promotions", "responsible gaming",
        "table manager", "table list", "waiting list", "hand history", "replay",
        "update required", "download", "welcome to", "home screen", "play now",
        "registration", "tournament list", "tournament lobby", "sit and go lobby",
        "game selection", "select a game", "cashier", "deposit", "withdraw", "bonus",
        "promotions", "news", "patch notes", "server status", "Brasillia", "Ireland", "Malta", "Philippines", "United Kingdom", "United States", "Australia",   
    ];

    protected virtual IReadOnlyCollection<string> TableKeywords =>
    [
        "nlhe", "n.l.h.e", "nlh", "nl hold'em", "nl holdem", "plo", "plh", "p.l.o", "omaha", "hold'em", "holdem",
        "no limit", "pot limit", "texas holdem", "cash game", "cashgame",
        "ring game", "ringgame", "tournament table", "table #", "seat ", "hand #",
        "6-max", "9-max", "sit & go", "sit and go", "sng", "spin & go", "spin and go",
        "heads-up", "heads up", "buy-in", "buy in", "play money", "blind", "blinds",
        "stack", "chips", "stake", "stakes", "tournament"
    ];

    public abstract PokerSite Site { get; }

    public virtual bool IsMatch(WindowSnapshot window)
    {
        if (!window.IsVisible || window.Width < 240 || window.Height < 160)
        {
            return false;
        }

        var process = Normalize(window.ProcessName);
        var title = Normalize(window.Title);
        var className = Normalize(window.ClassName);
        if (className is "shell_traywnd" or "progman" or "workerw" or "dwm")
        {
            return false;
        }

        if (ContainsAny(title, LobbyTokens) || ContainsAny(process, LobbyTokens))
        {
            return false;
        }

        var processMatches = ContainsAny(process, ProcessTokens);
        var titleMatches = ContainsAny(title, TitleTokens);
        if (!processMatches && !titleMatches)
        {
            return false;
        }

        // Títulos que são somente a marca representam normalmente o cliente principal/lobby.
        if (TitleTokens.Any(token => title.Equals(Normalize(token), StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        // O provider só classifica uma janela como mesa quando há também um sinal
        // de jogo ou uma estrutura típica de blinds, buy-in, número de mesa ou stack.
        return IsLikelyTableTitle(title);
    }

    protected bool IsLikelyTableTitle(string title)
    {
        if (ContainsAny(title, TableKeywords))
        {
            return true;
        }

        return false;
    }

    protected static string Normalize(string value)
    {
        return value.Trim().ToLowerInvariant()
            .Replace('\u2010', '-')
            .Replace('\u2011', '-')
            .Replace('\u2012', '-')
            .Replace('\u2013', '-')
            .Replace('\u2014', '-')
            .Replace('\u2212', '-')
            .Replace('\u2018', '\'')
            .Replace('\u2019', '\'')
            .Replace('\u00a0', ' ');
    }

    protected static bool ContainsAny(string value, IEnumerable<string> tokens) =>
        tokens.Any(token => value.Contains(Normalize(token), StringComparison.OrdinalIgnoreCase));
}

public sealed class PokerStarsProvider : WindowProviderBase
{
    protected override IReadOnlyCollection<string> ProcessTokens => ["pokerstars", "psclient", "pokerstarsclient"];
    protected override IReadOnlyCollection<string> TitleTokens => ["pokerstars", "pokerstars.eu", "pokerstars.es", "pokerstars.fr", "pokerstars.pt"];
    public override PokerSite Site => PokerSite.PokerStars;
}

public sealed class CoinPokerProvider : WindowProviderBase
{
    protected override IReadOnlyCollection<string> ProcessTokens =>
        [
            "coinpoker", "coin-poker", "coin poker", "coinpokerclient", "coinpokerdesktop",
            "coinpokerapp", "coinpokerclientapp", "coinpokerdesktopapp", "coinpokerwindows"
        ];

    protected override IReadOnlyCollection<string> TitleTokens =>
        ["coinpoker", "coin poker", "coinpoker desktop", "coin poker table"];

    private static IReadOnlyCollection<string> EmbeddedClientTokens =>
        ["electron", "chrome", "msedgewebview", "webview", "cef", "cefsharp", "qtwebengine"];

    private static IReadOnlyCollection<string> EmbeddedWindowClassTokens =>
        ["chrome_widgetwin", "cef", "electron", "qt515", "qt6"];

    private static IReadOnlyCollection<string> PokerGameKeywords =>
        [
            "nlhe", "n.l.h.e", "nlh", "nl hold'em", "nl holdem", "plo", "plh", "p.l.o", "omaha", "hold'em", "holdem",
            "no limit", "pot limit", "texas holdem", "6-max", "9-max", "heads-up"
        ];

    private static IReadOnlyCollection<string> StakeKeywords =>
        ["play money", "buy-in", "buy in", "chips", "stack", "blind", "blinds", "$", "€", "£"];

    public override PokerSite Site => PokerSite.CoinPoker;

    public override bool IsMatch(WindowSnapshot window)
    {
        if (!window.IsVisible || window.Width < 240 || window.Height < 160)
        {
            return false;
        }

        var title = Normalize(window.Title);
        var process = Normalize(window.ProcessName);
        var className = Normalize(window.ClassName);
        var isCoinPokerProcess = ContainsAny(process, ProcessTokens);

        if (IsAdministrativeWindow(title, process) || IsDesktopShell(className))
        {
            return false;
        }

        // O CoinPoker usa o mesmo processo nas mesas e no cliente. Portanto,
        // quando o processo é CoinPoker, não exigimos nenhum formato específico
        // de título: o nome da mesa pode ser arbitrário ou até estar vazio.
        if (isCoinPokerProcess)
        {
            // O título `CoinPoker` também aparece no cliente observado pelo
            // usuário; não o usamos para descartar a janela. O processo, a
            // visibilidade e as dimensões são os sinais confiáveis disponíveis.
            return true;
        }

        // Fallback para versões que hospedam as mesas em Electron/WebView/CEF
        // com um processo genérico, caso o processo CoinPoker não seja exposto.
        var hasGameKeyword = ContainsAny(title, PokerGameKeywords);
        var hasStakeStructure = HasStakeOrBuyInStructure(title);
        var hasEmbeddedClientSignal = ContainsAny(process, EmbeddedClientTokens)
            || ContainsAny(className, EmbeddedWindowClassTokens);
        return hasGameKeyword
            && (hasStakeStructure || (hasEmbeddedClientSignal && title.Any(char.IsDigit)));
    }

    private static bool IsDesktopShell(string className) =>
        className is "shell_traywnd" or "progman" or "workerw" or "dwm" or "chrome_widgetwin_1";

    private static bool IsAdministrativeWindow(string title, string process)
    {
        return process.Contains("launcher", StringComparison.Ordinal)
            || process.Contains("updater", StringComparison.Ordinal)
            || process.Contains("setup", StringComparison.Ordinal)
            || ContainsAny(title, [
                "lobby", "cashier", "cash desk", "settings", "preferences", "main menu",
                "login", "sign in", "welcome", "store", "shop", "account", "connection",
                "news", "promotions", "responsible gaming", "table manager", "table list",
                "waiting list", "hand history", "replay", "update required", "download",
                "home screen", "play now", "registration", "tournament list", "tournament lobby",
                "sit and go lobby", "game selection", "select a game"
            ]);
    }

    private static bool HasStakeOrBuyInStructure(string title)
    {
        var hasNumber = title.Any(char.IsDigit);
        var hasBlindSeparator = title.Contains('/')
            || title.Contains(" - ", StringComparison.Ordinal)
            || title.Contains('(')
            || title.Contains(':');
        var hasStakeKeyword = ContainsAny(title, StakeKeywords);
        var hasPloAcronym = title.Contains("plo", StringComparison.Ordinal)
            && hasNumber;
        var hasNlheAcronym = (title.Contains("nlhe", StringComparison.Ordinal)
                || title.Contains("n.l.h.e", StringComparison.Ordinal))
            && hasNumber;

        return hasStakeKeyword
            || hasPloAcronym
            || hasNlheAcronym
            || (hasNumber && hasBlindSeparator);
    }
}

public sealed class GGPokerProvider : WindowProviderBase
{
    protected override IReadOnlyCollection<string> ProcessTokens => ["ggpoker", "ggpokerclient", "gpc", "pokerok", "natural8", "natural8client", "n8"];
    protected override IReadOnlyCollection<string> TitleTokens => ["ggpoker", "gg poker", "pokerok", "natural8", "natural 8", "clubgg"];
    public override PokerSite Site => PokerSite.GGPoker;
}

public sealed class WptGlobalProvider : WindowProviderBase
{
    protected override IReadOnlyCollection<string> ProcessTokens =>
        [
            "wptglobal", "wptglobalclient", "wptglobalpoker", "wptglobaldesktop",
            "wptglobalpokerclient", "wptg", "wpt"
        ];

    protected override IReadOnlyCollection<string> TitleTokens =>
        ["wpt global", "wptglobal", "wpt global poker", "wptglobal poker", "wpt"];

    public override PokerSite Site => PokerSite.WptGlobal;
}

public sealed class WpnProvider : WindowProviderBase
{
    protected override IReadOnlyCollection<string> ProcessTokens =>
    [
        "americascardroom", "acr", "acrclient", "blackchippoker", "truepoker",
        "clubwpt", "betonline", "sportsbetting", "pokerking",
        "yapoker", "wpn", "wpnclient", "chicopoker", "juicystakes", "swcpoker"
    ];

    protected override IReadOnlyCollection<string> TitleTokens =>
    [
        "americas cardroom", "acr poker", "black chip", "truepoker", "club wpt",
        "betonline", "sportsbetting", "poker king", "ya poker", "winning poker",
        "world poker network", "chico poker", "juicy stakes", "swc poker"
    ];

    public override PokerSite Site => PokerSite.Wpn;
}

public sealed class PartyPokerProvider : WindowProviderBase
{
    protected override IReadOnlyCollection<string> ProcessTokens => ["partypoker", "partypokerclient", "party poker"];
    protected override IReadOnlyCollection<string> TitleTokens => ["partypoker", "party poker"];
    public override PokerSite Site => PokerSite.PartyPoker;
}

public sealed class Poker888Provider : WindowProviderBase
{
    protected override IReadOnlyCollection<string> ProcessTokens => ["888poker", "poker888", "poker888client", "pacificpoker"];
    protected override IReadOnlyCollection<string> TitleTokens => ["888poker", "888 poker", "888poker.com", "pacific poker"];
    public override PokerSite Site => PokerSite.Poker888;
}

public sealed class WinamaxProvider : WindowProviderBase
{
    protected override IReadOnlyCollection<string> ProcessTokens => ["winamax", "winamaxclient"];
    protected override IReadOnlyCollection<string> TitleTokens => ["winamax"];
    public override PokerSite Site => PokerSite.Winamax;
}

public sealed class UnibetProvider : WindowProviderBase
{
    protected override IReadOnlyCollection<string> ProcessTokens => ["unibet", "unibetpoker", "unibetclient"];
    protected override IReadOnlyCollection<string> TitleTokens => ["unibet poker", "unibet"];
    public override PokerSite Site => PokerSite.Unibet;
}

public sealed class IgnitionProvider : WindowProviderBase
{
    protected override IReadOnlyCollection<string> ProcessTokens => ["ignitionpoker", "ignition", "bodogpoker", "bodog"];
    protected override IReadOnlyCollection<string> TitleTokens => ["ignition poker", "ignition", "bodog poker", "bodog"];
    public override PokerSite Site => PokerSite.Ignition;
}

public sealed class GenericPokerProvider : WindowProviderBase
{
    protected override IReadOnlyCollection<string> ProcessTokens =>
    [
        "poker", "pokerclient", "poker client", "pokerdesktop", "poker desktop", "pokerbros",
        "clubgg", "globalpoker"
    ];

    protected override IReadOnlyCollection<string> TitleTokens =>
    [
        "poker table", "table #", "cash game", "ring game", "hold'em", "holdem",
        "texas holdem", "no limit", "pot limit", "tournament table", "sit & go",
        "6-max", "9-max", "seat ", "hand #"
    ];

    public override PokerSite Site => PokerSite.Other;

    public override bool IsMatch(WindowSnapshot window)
    {
        if (!base.IsMatch(window))
        {
            return false;
        }

        var process = Normalize(window.ProcessName);
        var title = Normalize(window.Title);
        var processLooksLikePokerClient = process.Contains("poker", StringComparison.Ordinal)
            || process.Contains("pokerclient", StringComparison.Ordinal)
            || process.Contains("pokerdesktop", StringComparison.Ordinal);
        var titleLooksLikeTable = IsLikelyTableTitle(title);

        // O fallback só aceita um processo de poker acompanhado por sinais
        // estruturais de mesa; não usa o nome individual da mesa.
        return processLooksLikePokerClient && titleLooksLikeTable;
    }
}
