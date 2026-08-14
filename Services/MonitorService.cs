using PokerLayoutPro.Core;
using PokerLayoutPro.Models;
using PokerLayoutPro.Native;

namespace PokerLayoutPro.Services;

public sealed class MonitorService : IMonitorService
{
    private readonly IFileLogger _logger;

    public MonitorService(IFileLogger logger) => _logger = logger;

    public IReadOnlyList<MonitorInfo> GetMonitors()
    {
        var monitors = new List<MonitorInfo>();
        try
        {
            NativeMethods.MonitorEnumProc callback = OnMonitorEnum;
            NativeMethods.EnumDisplayMonitors(0, 0, callback, 0);

            bool OnMonitorEnum(nint monitorHandle, nint hdcMonitor, ref NativeMethods.RECT monitorRect, nint data)
            {
                var info = new NativeMethods.MONITORINFOEX
                {
                    cbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MONITORINFOEX>(),
                    szDevice = string.Empty
                };
                if (NativeMethods.GetMonitorInfo(monitorHandle, ref info))
                {
                    var index = monitors.Count;
                    monitors.Add(new MonitorInfo
                    {
                        Index = index,
                        Name = $"Monitor {index + 1}",
                        DeviceName = info.szDevice,
                        Left = info.rcWork.Left,
                        Top = info.rcWork.Top,
                        Width = info.rcWork.Right - info.rcWork.Left,
                        Height = info.rcWork.Bottom - info.rcWork.Top,
                        IsPrimary = (info.dwFlags & 1) != 0
                    });
                }
                return true;
            }
        }
        catch (Exception exception)
        {
            _logger.Error("Não foi possível enumerar monitores.", exception);
        }

        return monitors.OrderByDescending(monitor => monitor.IsPrimary).ThenBy(monitor => monitor.Index).ToList();
    }

    public MonitorInfo? GetMonitorForWindow(nint handle)
    {
        try
        {
            var monitorHandle = NativeMethods.MonitorFromWindow(handle, NativeMethods.MONITOR_DEFAULTTONEAREST);
            if (monitorHandle == 0)
            {
                return null;
            }

            var info = new NativeMethods.MONITORINFOEX
            {
                cbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MONITORINFOEX>(),
                szDevice = string.Empty
            };
            if (!NativeMethods.GetMonitorInfo(monitorHandle, ref info))
            {
                return null;
            }

            return GetMonitors().FirstOrDefault(monitor => monitor.DeviceName.Equals(info.szDevice, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception exception)
        {
            _logger.Error("Falha ao localizar o monitor de uma janela.", exception);
            return null;
        }
    }

}

