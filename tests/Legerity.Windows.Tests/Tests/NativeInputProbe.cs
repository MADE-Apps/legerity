// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Runtime.InteropServices;
using System.Globalization;
using System.Text;

namespace Legerity.Windows.Tests.Tests;

internal static class NativeInputProbe
{
    public static bool WriteSnapshot(string phase, string expectedHandle)
    {
        var fixture = (nint)long.Parse(expectedHandle, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        var foreground = GetForegroundWindow();
        var foregroundThread = GetWindowThreadProcessId(foreground, out var foregroundPid);
        var info = new GuiThreadInfo { Size = Marshal.SizeOf<GuiThreadInfo>() };
        var guiAvailable = foregroundThread != 0 && GetGUIThreadInfo(foregroundThread, ref info);
        var positionAvailable = GetPhysicalCursorPos(out var position);
        var hit = positionAvailable ? WindowFromPhysicalPoint(position) : 0;
        var root = hit != 0 ? GetAncestor(hit, 2) : 0;
        var threadDesktop = GetThreadDesktop(GetCurrentThreadId());
        var inputDesktop = OpenInputDesktop(0, false, 1);
        try
        {
            TestContext.Out.WriteLine(
                $"Native input {phase}: cursor=({position.X},{position.Y}), valid={positionAvailable}, " +
                $"hit=0x{hit:X}, hitRoot=0x{root:X}, fixture=0x{expectedHandle}, foreground=0x{foreground:X}, " +
                $"foregroundPid={foregroundPid}, guiAvailable={guiAvailable}, active=0x{info.Active:X}, " +
                $"focus=0x{info.Focus:X}, capture=0x{info.Capture:X}, swapped={GetSystemMetrics(23)}, " +
                $"threadDesktop={GetDesktopName(threadDesktop)}, inputDesktop={GetDesktopName(inputDesktop)}, " +
                $"hitTitle='{GetWindowTitle(root)}', foregroundTitle='{GetWindowTitle(foreground)}'");
            return root == fixture && (info.Capture == 0 || GetAncestor(info.Capture, 2) == fixture);
        }
        finally
        {
            if (inputDesktop != 0)
            {
                CloseDesktop(inputDesktop);
            }
        }
    }

    private static string GetWindowTitle(nint window)
    {
        var title = new StringBuilder(128);
        _ = GetWindowText(window, title, title.Capacity);
        return title.ToString();
    }

    private static string GetDesktopName(nint desktop)
    {
        var name = new StringBuilder(128);
        return desktop != 0 && GetUserObjectInformation(desktop, 2, name, name.Capacity * sizeof(char), out _)
            ? name.ToString()
            : "<unavailable>";
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GuiThreadInfo
    {
        public int Size, Flags;
        public nint Active, Focus, Capture, MenuOwner, MoveSize, Caret;
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetPhysicalCursorPos(out Point point);

    [DllImport("user32.dll")]
    private static extern nint WindowFromPhysicalPoint(Point point);

    [DllImport("user32.dll")]
    private static extern nint GetAncestor(nint window, uint flags);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint window, StringBuilder title, int capacity);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint process);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetGUIThreadInfo(uint thread, ref GuiThreadInfo info);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern nint GetThreadDesktop(uint thread);

    [DllImport("user32.dll")]
    private static extern nint OpenInputDesktop(uint flags, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint access);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseDesktop(nint desktop);

    [DllImport("user32.dll", EntryPoint = "GetUserObjectInformationW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetUserObjectInformation(nint handle, int index, StringBuilder data, int length, out int needed);
}
