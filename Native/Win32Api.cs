namespace PokerLayoutPro.Native;

/// <summary>
/// Compatibilidade para código antigo que referenciava Win32Api em vez de NativeMethods.
/// </summary>
public static class Win32Api
{
    public const uint SWP_NOSIZE = 0x0001;
    public const uint SWP_NOMOVE = 0x0002;
    public const uint SWP_NOZORDER = 0x0004;
    public const uint SWP_NOACTIVATE = 0x0010;
    public const uint SWP_NOOWNERZORDER = 0x0200;
    public const uint SWP_SHOWWINDOW = 0x0040;
}

