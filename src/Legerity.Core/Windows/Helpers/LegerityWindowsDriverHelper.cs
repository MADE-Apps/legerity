// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics;
using System.Net;
using Legerity.Windows.Exceptions;

namespace Legerity.Windows.Helpers;

/// <summary>
/// Defines a helper class for the Legerity Windows Driver.
/// </summary>
public static class LegerityWindowsDriverHelper
{
    private static readonly object HostLock = new();
    private static readonly Dictionary<int, Host> Hosts = new();

    static LegerityWindowsDriverHelper()
    {
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Stop();
    }

    /// <summary>
    /// Gets or sets the path to the Legerity Windows Driver executable.
    /// <para>
    /// When not set, the helper searches for <c>Legerity.WindowsDriver.exe</c> on the system PATH.
    /// </para>
    /// </summary>
    public static string DriverPath { get; set; }

    /// <summary>
    /// Starts the Legerity Windows Driver server on the specified port.
    /// </summary>
    /// <param name="port">The port to run the driver server on. Default is 4723.</param>
    /// <exception cref="WindowsDriverLoadFailedException">Thrown when the driver fails to start.</exception>
    public static void Run(int port = 4723)
    {
        lock (HostLock)
        {
            GetOrStartHost(port);
        }
    }

    internal static Host? Acquire(int port, bool launch)
    {
        lock (HostLock)
        {
            if (!Hosts.TryGetValue(port, out var host) || host.Process.HasExited)
            {
                if (!launch)
                {
                    return null;
                }

                host = GetOrStartHost(port);
            }

            host.Leases++;
            return host;
        }
    }

    internal static void Release(Host host, bool stopServer)
    {
        lock (HostLock)
        {
            host.Leases--;
            host.StopRequested |= stopServer;
            if (host.Leases == 0 && host.StopRequested && Hosts.TryGetValue(host.Port, out var current) && ReferenceEquals(host, current))
            {
                Hosts.Remove(host.Port);
                StopHost(host.Process);
            }
        }
    }

    private static Host GetOrStartHost(int port)
    {
        if (Hosts.TryGetValue(port, out var current))
        {
            if (!current.Process.HasExited)
            {
                return current;
            }

            Hosts.Remove(port);
            current.Process.Dispose();
        }

        var exePath = ResolveDriverPath();
        Process? process = null;

        try
        {
            process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = $"--port {port}",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                }
            };

            process.Start();
            WaitForServerReady(process, port, TimeSpan.FromSeconds(30));
            var host = new Host(port, process);
            Hosts.Add(port, host);
            return host;
        }
        catch (Exception ex)
        {
            if (process != null)
            {
                StopHost(process);
            }

            if (ex is WindowsDriverLoadFailedException)
            {
                throw;
            }

            throw new WindowsDriverLoadFailedException($"The Legerity Windows Driver could not be started: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Explicitly stops all Legerity Windows Driver processes started by this helper.
    /// </summary>
    public static void Stop()
    {
        lock (HostLock)
        {
            foreach (var host in Hosts.Values)
            {
                StopHost(host.Process);
            }

            Hosts.Clear();
        }
    }

    private static void StopHost(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill();
                process.WaitForExit(5000);
            }
        }
        catch (InvalidOperationException)
        {
            // The process may not have started, or may have exited between the check and Kill.
        }
        finally
        {
            process.Dispose();
        }
    }

    private static void WaitForServerReady(Process process, int port, TimeSpan timeout)
    {
        using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var deadline = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < deadline)
        {
            if (process.HasExited)
            {
                throw new WindowsDriverLoadFailedException($"The Legerity Windows Driver exited before becoming ready on port {port} (exit code {process.ExitCode}).");
            }

            try
            {
                using var response = httpClient
                    .GetAsync($"http://localhost:{port}/status")
                    .GetAwaiter().GetResult();

                if (response.StatusCode == HttpStatusCode.OK)
                {
                    return;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                // Server not ready yet
            }

            Thread.Sleep(250);
        }

        throw new WindowsDriverLoadFailedException(
            $"Legerity Windows Driver did not become ready on port {port} within {timeout.TotalSeconds}s.");
    }

    internal sealed class Host(int port, Process process)
    {
        public int Port { get; } = port;
        public Process Process { get; } = process;
        public int Leases { get; set; }
        public bool StopRequested { get; set; }
    }

    private static string ResolveDriverPath()
    {
        const string exeName = "Legerity.WindowsDriver.exe";

        // 1. Explicit path set by caller
        if (!string.IsNullOrEmpty(DriverPath))
        {
            if (File.Exists(DriverPath))
            {
                return DriverPath;
            }

            throw new WindowsDriverLoadFailedException(
                $"The Legerity Windows Driver was not found at the specified path: {DriverPath}");
        }

        // 2. Check PATH for the executable
        var pathDirs = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator) ?? [];
        foreach (var dir in pathDirs)
        {
            var exeCandidate = Path.Combine(dir, exeName);
            if (File.Exists(exeCandidate))
            {
                return exeCandidate;
            }
        }

        // 3. Check local build output (development scenario)
        var assemblyDir = Path.GetDirectoryName(typeof(LegerityWindowsDriverHelper).Assembly.Location);
        if (assemblyDir != null)
        {
            var searchDir = new DirectoryInfo(assemblyDir);
            while (searchDir != null)
            {
                foreach (var config in new[] { "Debug", "Release" })
                {
                    foreach (var tfm in new[] { "net10.0-windows", "net10.0" })
                    {
                        var tfmDir = Path.Combine(searchDir.FullName, "tools", "Legerity.WindowsDriver", "bin", config, tfm);
                        if (Directory.Exists(tfmDir))
                        {
                            var matches = Directory.GetFiles(tfmDir, exeName, SearchOption.AllDirectories);
                            if (matches.Length > 0)
                            {
                                return matches[0];
                            }
                        }
                    }
                }

                searchDir = searchDir.Parent;
            }
        }

        throw new WindowsDriverLoadFailedException(
            $"The Legerity Windows Driver executable could not be found. " +
            "Download it from https://github.com/MADE-Apps/legerity/releases and add it to your PATH, " +
            "or set LegerityWindowsDriverHelper.DriverPath to the executable location.");
    }
}
