using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace CPTrace.App.Services;

/// <summary>
/// Loads the app's .ico (a WPF resource) as a native HICON, which tray balloon notifications need
/// for a custom large icon. Picks the smallest frame at least as big as the system large-icon size
/// so Windows downsamples a sharp frame instead of upscaling a blurry one.
/// </summary>
internal sealed class NativeAppIcon : IDisposable
{
    private const int SmCxIcon = 11;
    private const uint IconVersion = 0x00030000;

    public IntPtr Handle { get; private set; }

    private NativeAppIcon(IntPtr handle) => Handle = handle;

    public static NativeAppIcon? TryLoad(string packUri)
    {
        try
        {
            var info = Application.GetResourceStream(new Uri(packUri));
            if (info is null)
            {
                return null;
            }

            byte[] bytes;
            using (var stream = info.Stream)
            using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                bytes = buffer.ToArray();
            }

            var target = Math.Max(32, GetSystemMetricsForDpi(SmCxIcon));
            var (offset, length) = PickFrame(bytes, target);
            if (length <= 0)
            {
                return null;
            }

            var handle = CreateIconFromResourceEx(ref bytes[offset], (uint)length, true, IconVersion, target, target, 0);
            return handle == IntPtr.Zero ? null : new NativeAppIcon(handle);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Loading native app icon failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>Returns the byte range of the best ICONDIR entry for <paramref name="target"/> pixels.</summary>
    internal static (int Offset, int Length) PickFrame(byte[] ico, int target)
    {
        if (ico.Length < 6)
        {
            return (0, 0);
        }

        int count = BitConverter.ToUInt16(ico, 4);
        (int Size, int Offset, int Length) best = (0, 0, 0);
        for (var i = 0; i < count; i++)
        {
            var entry = 6 + (16 * i);
            if (entry + 16 > ico.Length)
            {
                break;
            }

            var size = ico[entry] == 0 ? 256 : ico[entry];
            var length = (int)BitConverter.ToUInt32(ico, entry + 8);
            var offset = (int)BitConverter.ToUInt32(ico, entry + 12);
            if (offset < 0 || length <= 0 || offset + length > ico.Length)
            {
                continue;
            }

            var better = best.Length == 0
                || (size >= target && (best.Size < target || size < best.Size))
                || (size < target && best.Size < target && size > best.Size);
            if (better)
            {
                best = (size, offset, length);
            }
        }

        return (best.Offset, best.Length);
    }

    private static int GetSystemMetricsForDpi(int index)
    {
        try
        {
            return GetSystemMetricsForDpiNative(index, GetDpiForSystem());
        }
        catch (EntryPointNotFoundException)
        {
            return GetSystemMetrics(index);
        }
    }

    public void Dispose()
    {
        if (Handle != IntPtr.Zero)
        {
            DestroyIcon(Handle);
            Handle = IntPtr.Zero;
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreateIconFromResourceEx(ref byte presbits, uint dwResSize, bool fIcon, uint dwVer, int cxDesired, int cyDesired, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetSystemMetricsForDpi")]
    private static extern int GetSystemMetricsForDpiNative(int nIndex, uint dpi);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForSystem();
}
