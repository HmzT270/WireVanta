using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace WireVanta.Desktop;

/// <summary>
/// Returns keyboard focus from the accessibility child window of WebView2 to the window that handles keys.
/// Narrator activates a link or button through UI Automation, and Windows then moves keyboard focus to
/// Chrome_RenderWidgetHostHWND. That window exists only for assistive technology and drops every key, so Tab stops
/// working. Microsoft Edge does not show the problem with the same page.
/// </summary>
internal sealed class WebViewKeyboardFocus : IDisposable
{
    private const uint ObjectFocus = 0x8005;
    private const uint RootAncestor = 2;
    private const string AccessibilityWindow = "Chrome_RenderWidgetHostHWND";

    private readonly nint host;
    private readonly WinEventHandler handler;
    private nint hook;

    private delegate void WinEventHandler(nint hook, uint kind, nint window, int objectId, int childId, uint thread, uint time);

    public WebViewKeyboardFocus(Window owner, uint browserProcessId)
    {
        host = new WindowInteropHelper(owner).Handle;
        // The delegate must stay referenced for as long as the hook is registered.
        handler = OnFocus;
        hook = SetWinEventHook(ObjectFocus, ObjectFocus, 0, handler, browserProcessId, 0, 0);
    }

    public void Dispose()
    {
        if (hook != 0)
        {
            _ = UnhookWinEvent(hook);
            hook = 0;
        }
    }

    private void OnFocus(nint source, uint kind, nint window, int objectId, int childId, uint thread, uint time)
    {
        var info = new GuiThreadInfo { Size = Marshal.SizeOf<GuiThreadInfo>() };
        if (window == 0 || GetAncestor(window, RootAncestor) != host || !GetGUIThreadInfo(0, ref info) ||
            !IsAccessibilityWindow(info.Focus) || GetAncestor(info.Focus, RootAncestor) != host)
        {
            return;
        }

        _ = SetFocus(GetParent(info.Focus));
    }

    private static bool IsAccessibilityWindow(nint window)
    {
        var name = new char[AccessibilityWindow.Length + 2];
        var length = window == 0 ? 0 : GetClassName(window, name, name.Length);
        return name.AsSpan(0, length).SequenceEqual(AccessibilityWindow);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GuiThreadInfo
    {
        public int Size;
        public int Flags;
        public nint Active;
        public nint Focus;
        public nint Capture;
        public nint MenuOwner;
        public nint MoveSize;
        public nint Caret;
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint SetWinEventHook(uint first, uint last, nint module, WinEventHandler handler, uint process, uint thread, uint flags);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWinEvent(nint hook);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetGUIThreadInfo(uint thread, ref GuiThreadInfo info);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetAncestor(nint window, uint flags);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetParent(nint window);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint SetFocus(nint window);

    [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetClassName(nint window, [Out] char[] name, int capacity);
}
