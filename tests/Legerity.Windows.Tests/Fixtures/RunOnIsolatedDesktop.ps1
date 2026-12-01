param(
    [Parameter(Mandatory)] [string] $Project,
    [string] $Filter = 'FullyQualifiedName~WindowsDriverSmokeTests',
    [string] $TrxName,
    [ValidateRange(1, 45)] [int] $TimeoutMinutes = 5
)

$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ARCH -ne 'ARM64') {
    throw 'The isolated input desktop is only for the dedicated hosted Windows ARM64 job.'
}

Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

public static class IsolatedTestDesktop
{
    public static int Run(string shell, string command, string directory, uint timeout)
    {
        const uint SwitchDesktopAccess = 0x0100;
        const uint DesktopAccess = 0x01FF;
        const uint WaitTimeout = 0x0102;
        const uint CreateNoWindow = 0x08000000;
        var original = OpenInputDesktop(0, false, SwitchDesktopAccess);
        if (original == IntPtr.Zero)
            throw Error("OpenInputDesktop");

        var desktop = IntPtr.Zero;
        bool switched = false;
        var child = new ProcessInfo();
        try
        {
            string name = "LegeritySmoke-" + Guid.NewGuid().ToString("N");
            desktop = CreateDesktop(name, null, IntPtr.Zero, 0, DesktopAccess, IntPtr.Zero);
            if (desktop == IntPtr.Zero)
                throw Error("CreateDesktop");

            if (!SwitchDesktop(desktop))
                throw Error("SwitchDesktop to test desktop");
            switched = true;

            var startup = new StartupInfo
            {
                Size = Marshal.SizeOf<StartupInfo>(),
                Desktop = @"WinSta0\" + name
            };
            if (!CreateProcess(shell, new StringBuilder(command), IntPtr.Zero, IntPtr.Zero, false,
                CreateNoWindow, IntPtr.Zero, directory, ref startup, out child))
                throw Error("CreateProcess on test desktop");

            uint result = WaitForSingleObject(child.Process, timeout);
            if (result == WaitTimeout)
            {
                StopTestProcessTree(child);
                throw new TimeoutException("Timed out waiting for isolated test process " + child.Id + "; its process tree was stopped.");
            }
            if (result != 0 || !GetExitCodeProcess(child.Process, out var exitCode))
                throw Error("Wait for isolated test process");
            return (int)exitCode;
        }
        finally
        {
            bool restored = !switched || SwitchDesktop(original);
            int restoreError = Marshal.GetLastWin32Error();
            if (child.Thread != IntPtr.Zero) CloseHandle(child.Thread);
            if (child.Process != IntPtr.Zero) CloseHandle(child.Process);
            if (desktop != IntPtr.Zero) CloseDesktop(desktop);
            CloseDesktop(original);
            if (!restored)
                throw new Win32Exception(restoreError, "Could not restore the original input desktop.");
        }
    }

    private static void StopTestProcessTree(ProcessInfo child)
    {
        try
        {
            using (var process = Process.GetProcessById((int)child.Id))
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (ArgumentException) when (WaitForSingleObject(child.Process, 0) == 0)
        {
        }
        catch (InvalidOperationException) when (WaitForSingleObject(child.Process, 0) == 0)
        {
        }

        if (WaitForSingleObject(child.Process, 5_000) != 0)
            throw new TimeoutException("Isolated test process " + child.Id + " did not exit after stopping its process tree.");
    }

    private static Win32Exception Error(string operation) =>
        new Win32Exception(Marshal.GetLastWin32Error(), operation + " failed.");

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartupInfo
    {
        public int Size;
        public string Reserved, Desktop, Title;
        public int X, Y, Width, Height, XChars, YChars, Fill, Flags;
        public short ShowWindow, ReservedSize;
        public IntPtr ReservedData, StdIn, StdOut, StdErr;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInfo
    {
        public IntPtr Process, Thread;
        public uint Id, ThreadId;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateDesktop(string name, string device, IntPtr mode,
        uint flags, uint access, IntPtr attributes);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SwitchDesktop(IntPtr desktop);

    [DllImport("user32.dll")]
    private static extern bool CloseDesktop(IntPtr desktop);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateProcess(string application, StringBuilder command, IntPtr processAttributes,
        IntPtr threadAttributes, bool inheritHandles, uint flags, IntPtr environment, string directory,
        ref StartupInfo startup, out ProcessInfo process);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(IntPtr handle, uint timeout);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetExitCodeProcess(IntPtr process, out uint exitCode);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
'@

$log = Join-Path $env:RUNNER_TEMP 'legerity-isolated-tests.log'
$shell = Join-Path $env:SystemRoot 'System32\cmd.exe'
$dotnet = (Get-Command dotnet).Source
$filterArgument = if ($Filter) { '--filter "{0}"' -f $Filter } else { '' }
$trxArgument = if ($TrxName) { '--logger "trx;LogFileName={0}" --results-directory "{1}"' -f $TrxName, $env:RUNNER_TEMP } else { '' }
$command = ('"{0}" /d /s /c ""{1}" test "{2}" --configuration Release --no-build --no-restore {3} --logger "console;verbosity=detailed" {4} > "{5}" 2>&1"' -f $shell, $dotnet, $Project, $filterArgument, $trxArgument, $log)
try {
    $result = [IsolatedTestDesktop]::Run($shell, $command, (Get-Location).Path, $TimeoutMinutes * 60000)
    if ($result -ne 0) { throw "Isolated Windows tests exited with code $result." }
} finally {
    if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log }
}
