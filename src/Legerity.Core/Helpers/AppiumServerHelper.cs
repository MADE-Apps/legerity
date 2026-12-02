// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Legerity.Exceptions;
using OpenQA.Selenium.Appium.Service;
using OpenQA.Selenium.Appium.Service.Options;

namespace Legerity.Helpers;
/// <summary>
/// Defines a helper class for launching a local Appium server.
/// </summary>
public static class AppiumServerHelper
{
    private static readonly object Gate = new();
    private static readonly Dictionary<int, Host> Hosts = new();

    static AppiumServerHelper()
    {
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Stop();
    }

    /// <summary>
    /// Loads an instance of the Appium server process.
    /// </summary>
    /// <exception cref="AppiumServerLoadFailedException">Thrown when the Appium server fails to load.</exception>
    public static void Run()
    {
        lock (Gate)
        {
            GetOrStartHost(4723, "/");
        }
    }

    internal static Host? Acquire(Uri endpoint, bool launch)
    {
        if (!endpoint.IsLoopback || endpoint.Scheme != Uri.UriSchemeHttp)
        {
            return launch
                ? throw new ArgumentException("Automatic Appium hosting requires a loopback HTTP endpoint.", nameof(endpoint))
                : null;
        }

        var path = endpoint.AbsolutePath.TrimEnd('/');
        if (path.Length == 0)
        {
            path = "/";
        }

        lock (Gate)
        {
            if (!Hosts.TryGetValue(endpoint.Port, out var host) || !host.Service.IsRunning)
            {
                if (!launch)
                {
                    return null;
                }

                if (endpoint.Host is not ("localhost" or "127.0.0.1"))
                {
                    throw new ArgumentException("Automatic Appium hosting binds to IPv4 loopback; use localhost or 127.0.0.1.", nameof(endpoint));
                }

                host = GetOrStartHost(endpoint.Port, path);
            }

            if (!StringComparer.Ordinal.Equals(path, host.BasePath))
            {
                throw new ArgumentException($"The owned Appium server on port {endpoint.Port} uses base path '{host.BasePath}'.", nameof(endpoint));
            }

            host.ActiveLeases++;
            return host;
        }
    }

    internal static void Release(Host host, bool stopServer)
    {
        lock (Gate)
        {
            host.ActiveLeases--;
            host.StopRequested |= stopServer;
            if (host.ActiveLeases == 0 && host.StopRequested &&
                Hosts.TryGetValue(host.Port, out var current) && ReferenceEquals(current, host))
            {
                Hosts.Remove(host.Port);
                host.Service.Dispose();
            }
        }
    }

    private static Host GetOrStartHost(int port, string path)
    {
        if (Hosts.TryGetValue(port, out var host))
        {
            if (host.Service.IsRunning)
            {
                return host;
            }

            Hosts.Remove(port);
            host.Service.Dispose();
        }

        AppiumLocalService? service = null;
        try
        {
            service = new AppiumServiceBuilder().WithIPAddress("127.0.0.1").UsingPort(port)
                .WithArguments(new OptionCollector().AddArguments(GeneralOptionList.BasePath(path)))
                .Build();
            service.Start();
            host = new Host(port, path, service);
            Hosts.Add(port, host);
            return host;
        }
        catch (Exception ex)
        {
            service?.Dispose();
            throw new AppiumServerLoadFailedException(ex);
        }
    }

    /// <summary>
    /// Explicitly stops all Appium processes started by this helper.
    /// </summary>
    public static void Stop()
    {
        lock (Gate)
        {
            foreach (var host in Hosts.Values)
            {
                host.Service.Dispose();
            }

            Hosts.Clear();
        }
    }

    internal sealed class Host(int port, string basePath, AppiumLocalService service)
    {
        public int Port { get; } = port;
        public string BasePath { get; } = basePath;
        public AppiumLocalService Service { get; } = service;
        public int ActiveLeases { get; set; }
        public bool StopRequested { get; set; }
    }
}