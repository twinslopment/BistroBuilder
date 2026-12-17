using System;
using System.Collections;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

/// <summary>Fits normal windows in the monitor work area and uses native pixels for borderless fullscreen.</summary>
public sealed class BistroBuilderDisplaySettings : MonoBehaviour
{
    private const string FullscreenPreference = "BB.Options.FullScreen";
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private static IntPtr windowHandle;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if (Application.isEditor || Application.isBatchMode) return;
        var host = new GameObject("BB_DisplaySettings", typeof(BistroBuilderDisplaySettings));
        DontDestroyOnLoad(host);
    }

    private IEnumerator Start()
    {
        // Wait until Unity knows the display hosting the player window.
        yield return null;
        string[] args = Environment.GetCommandLineArgs();
        bool fullscreen = PlayerPrefs.GetInt(FullscreenPreference, Screen.fullScreen ? 1 : 0) == 1;
        int mode = Array.FindIndex(args, value => string.Equals(value, "-screen-fullscreen", StringComparison.OrdinalIgnoreCase));
        if (mode >= 0 && mode + 1 < args.Length) fullscreen = args[mode + 1] != "0";
        bool explicitSize = Array.Exists(args, value =>
            string.Equals(value, "-screen-width", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "-screen-height", StringComparison.OrdinalIgnoreCase));

        // Explicit command-line sizes remain available for windowed play and resolution QA.
        if (fullscreen && !explicitSize) SetFullscreen(true);
        else Screen.fullScreenMode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

        yield return new WaitForSecondsRealtime(.5f);
        Debug.Log($"BB_DISPLAY_RESOLVED|{Screen.width}x{Screen.height}|MODE={Screen.fullScreenMode}|MONITOR={Screen.mainWindowDisplayInfo.width}x{Screen.mainWindowDisplayInfo.height}");
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if (!explicitSize)
        {
            var delay = new WaitForSecondsRealtime(.4f);
            bool alreadyWindowed = false;
            while (true)
            {
                bool windowed = Screen.fullScreenMode == FullScreenMode.Windowed;
                alreadyWindowed = windowed && TryFitWindowedWorkArea(!alreadyWindowed);
                yield return delay;
            }
        }
#endif
        Destroy(gameObject);
    }

    public static void SetFullscreen(bool fullscreen)
    {
        if (Application.isEditor) return;
        if (!fullscreen)
        {
            Screen.fullScreenMode = FullScreenMode.Windowed;
            return;
        }

        var display = Screen.mainWindowDisplayInfo;
        int width = display.width > 0 ? display.width : Display.main.systemWidth;
        int height = display.height > 0 ? display.height : Display.main.systemHeight;
        if (width <= 0 || height <= 0) return;
        Debug.Log($"BB_DISPLAY_NATIVE|FROM={Screen.width}x{Screen.height}|TO={width}x{height}");
        Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
    }

    /// <summary>Keeps the real Windows frame, including its titlebar, clear of the taskbar.</summary>
    public static bool TryFitWindowedWorkArea(bool bringIntoView = true)
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if (!TryReadWindowBounds(out var window, out var desktop)) return false;
        int originalWidth = window.right - window.left;
        int originalHeight = window.bottom - window.top;
        int width = Math.Min(originalWidth, desktop.right - desktop.left);
        int height = Math.Min(originalHeight, desktop.bottom - desktop.top);
        if (!bringIntoView && width == originalWidth && height == originalHeight)
            return true;
        int x = Math.Clamp(window.left, desktop.left, desktop.right - width);
        int y = Math.Clamp(window.top, desktop.top, desktop.bottom - height);
        if (x == window.left && y == window.top && width == originalWidth && height == originalHeight)
            return true;
        if (!SetWindowPos(windowHandle, IntPtr.Zero, x, y, width, height, 0x0014)) // NOACTIVATE | NOZORDER
            return false;
        Debug.Log($"BB_WINDOW_FIT|FROM={originalWidth}x{originalHeight}|TO={width}x{height}|WORK={desktop.right-desktop.left}x{desktop.bottom-desktop.top}");
        return true;
#else
        return false;
#endif
    }

    public static bool IsWindowedInsideWorkArea()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        return TryReadWindowBounds(out var window, out var desktop) &&
            window.left >= desktop.left && window.top >= desktop.top &&
            window.right <= desktop.right && window.bottom <= desktop.bottom;
#else
        return false;
#endif
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private static bool TryReadWindowBounds(out WinRect window, out WinRect desktop)
    {
        window = desktop = default;
        if (Screen.fullScreenMode != FullScreenMode.Windowed) return false;
        if (windowHandle == IntPtr.Zero || !IsWindow(windowHandle))
        {
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            windowHandle = process.MainWindowHandle;
        }
        if (windowHandle == IntPtr.Zero || IsIconic(windowHandle) || IsZoomed(windowHandle) ||
            !GetWindowRect(windowHandle, out window)) return false;
        var monitor = MonitorFromWindow(windowHandle, 2); // nearest
        var info = new MonitorInfo { size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return false;
        desktop = info.work;
        return desktop.right > desktop.left && desktop.bottom > desktop.top;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WinRect { public int left, top, right, bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int size; public WinRect monitor, work; public int flags; }

    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr window);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out WinRect rect);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr window, int flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, int flags);
#endif
}
