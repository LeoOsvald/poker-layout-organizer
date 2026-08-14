using PokerLayoutPro.Core;
using PokerLayoutPro.Models;
using PokerLayoutPro.Native;

namespace PokerLayoutPro.Services;

public sealed class WindowOrganizer : IWindowOrganizer
{
    private readonly IFileLogger _logger;

    public WindowOrganizer(IFileLogger logger)
    {
        _logger = logger;
    }

    public Task<int> ArrangeAsync(IEnumerable<PokerTableWindow> tables, LayoutDefinition layout, CancellationToken cancellationToken = default)
    {
        var tableList = tables
            .Where(table => table.IsVisible && table.NativeHandle != 0)
            .ToList();
        var slots = layout.Slots
            .Where(slot => slot.IsEnabled && slot.Width > 0 && slot.Height > 0)
            .ToList();

        if (tableList.Count == 0 || slots.Count == 0)
        {
            return Task.FromResult(0);
        }

        var moved = 0;
        for (var tableIndex = 0; tableIndex < tableList.Count; tableIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var table = tableList[tableIndex];
            var slot = slots[tableIndex % slots.Count];

            try
            {
                if (!NativeMethods.IsWindow(table.NativeHandle))
                {
                    continue;
                }

                if (NativeMethods.IsIconic(table.NativeHandle))
                {
                    NativeMethods.ShowWindow(table.NativeHandle, NativeMethods.SW_RESTORE);
                }

                // X/Y são coordenadas de tela persistidas no editor; não há snap, clamp ou recalculo.
                var result = NativeMethods.SetWindowPos(
                    table.NativeHandle,
                    0,
                    slot.X,
                    slot.Y,
                    slot.Width,
                    slot.Height,
                    NativeMethods.SWP_NOACTIVATE |
                    NativeMethods.SWP_NOOWNERZORDER |
                    NativeMethods.SWP_SHOWWINDOW);

                if (!result)
                {
                    result = NativeMethods.MoveWindow(table.NativeHandle, slot.X, slot.Y, slot.Width, slot.Height, true);
                }

                if (result)
                {
                    moved++;
                    _logger.Information($"Mesa movida: {table.Title} → ({slot.X},{slot.Y},{slot.Width}×{slot.Height})");
                }
                else
                {
                    _logger.Warning($"Não foi possível mover a mesa: {table.Title}");
                }
            }
            catch (Exception exception)
            {
                _logger.Error($"Erro ao organizar a mesa: {table.Title}", exception);
            }
        }

        return Task.FromResult(moved);
    }
}
