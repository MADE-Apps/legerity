namespace Legerity.WindowsDriver.Automation;

using System.Collections.Concurrent;
using Legerity.WindowsDriver.Exceptions;

public sealed class SessionManager
{
    private readonly ConcurrentDictionary<string, SessionEntry> _sessions = new();

    internal DriverSession CreateSession(Dictionary<string, object> capabilities, Action<DriverSession> initialize)
    {
        var id = Guid.NewGuid().ToString();
        var session = new DriverSession(id, capabilities);
        try
        {
            initialize(session);
        }
        catch
        {
            session.Dispose();
            throw;
        }

        _sessions[id] = new SessionEntry(session);
        return session;
    }

    internal DriverSession GetSession(string sessionId) => GetEntry(sessionId).Session;

    internal async Task ExecuteAsync(string sessionId, Func<Task> command, CancellationToken cancellationToken)
    {
        var entry = GetEntry(sessionId);
        await entry.Gate.WaitAsync(cancellationToken);
        try
        {
            // A request may have found the entry before DELETE entered the gate.
            if (entry.Deleted)
            {
                throw InvalidSession(sessionId);
            }

            await command();
        }
        finally
        {
            entry.Gate.Release();
        }
    }

    internal void DeleteSession(string sessionId)
    {
        if (_sessions.TryRemove(sessionId, out var entry))
        {
            entry.Deleted = true;
            entry.Session.Dispose();
        }
    }

    private SessionEntry GetEntry(string sessionId) =>
        _sessions.TryGetValue(sessionId, out var entry) ? entry : throw InvalidSession(sessionId);

    private static WebDriverException InvalidSession(string sessionId) =>
        new(WebDriverErrors.InvalidSessionId, $"No active session with ID: {sessionId}", 404);

    private sealed class SessionEntry(DriverSession session)
    {
        public DriverSession Session { get; } = session;
        public SemaphoreSlim Gate { get; } = new(1, 1);
        public bool Deleted { get; set; }
    }
}
