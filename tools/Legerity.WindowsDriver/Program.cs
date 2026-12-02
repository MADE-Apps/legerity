using System.Globalization;
using System.Net;
using Legerity.WindowsDriver.Automation;
using Legerity.WindowsDriver.Endpoints;
using Legerity.WindowsDriver.Middleware;

if (!OperatingSystem.IsWindows())
{
    Console.Error.WriteLine("Legerity Windows Driver requires Windows.");
    return 1;
}

var port = 4723;
var configurationArgs = new List<string>();

for (int i = 0; i < args.Length; i++)
{
    var argument = args[i];
    string? value;
    if (argument is "--port" or "-p")
    {
        value = ++i < args.Length ? args[i] : null;
    }
    else if (argument.StartsWith("--port=", StringComparison.Ordinal))
    {
        value = argument["--port=".Length..];
    }
    else
    {
        configurationArgs.Add(argument);
        continue;
    }

    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out port) || port is < 1 or > 65535)
    {
        Console.Error.WriteLine("The Windows Driver port must be an integer from 1 to 65535.");
        return 1;
    }
}

var builder = WebApplication.CreateBuilder(configurationArgs.ToArray());
builder.WebHost.UseUrls($"http://localhost:{port}");
builder.Logging.SetMinimumLevel(LogLevel.Information);

var app = builder.Build();

app.UseMiddleware<WebDriverErrorMiddleware>();
app.Use(async (context, next) =>
{
    var host = context.Request.Host.Host;
    if (context.Request.Headers.ContainsKey("Origin") ||
        (!host.Equals("localhost", StringComparison.OrdinalIgnoreCase) &&
         (!IPAddress.TryParse(host.Trim('[', ']'), out var address) || !IPAddress.IsLoopback(address))))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    await next(context);
});

var sessionManager = new SessionManager();
app.UseRouting();
app.Use((context, next) => context.GetRouteValue("sessionId") is string sessionId
    ? sessionManager.ExecuteAsync(sessionId, () => next(context), context.RequestAborted)
    : next(context));
app.MapWebDriverRoutes(sessionManager);

Console.WriteLine($"Legerity Windows Driver listening on http://localhost:{port}");
Console.WriteLine("Press Ctrl+C to stop.");

app.Run();

return 0;
