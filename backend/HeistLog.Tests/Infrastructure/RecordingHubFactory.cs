using System.Collections.Concurrent;
using HeistLog.Api.Hubs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace HeistLog.Tests.Infrastructure;

/// <summary>
/// Test factory that replaces IHubContext&lt;GameHub&gt; with a recorder, so tests can assert
/// which SignalR groups an event was sent to (e.g. that hidden-entity events reach only the GM).
/// </summary>
public class RecordingHubFactory : TestWebApplicationFactory
{
    public RecordingHubContext Hub { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IHubContext<GameHub>>(Hub);
        });
    }
}

public record HubSend(string Target, string Method, object?[] Args);

public class RecordingHubContext : IHubContext<GameHub>
{
    public ConcurrentQueue<HubSend> Sends { get; } = new();

    public IHubClients Clients { get; }
    public IGroupManager Groups { get; } = new NoopGroupManager();

    public RecordingHubContext() => Clients = new RecordingClients(Sends);

    private sealed class RecordingClients(ConcurrentQueue<HubSend> sends) : IHubClients
    {
        private IClientProxy Proxy(string target) => new RecordingProxy(target, sends);

        public IClientProxy All => Proxy("all");
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => Proxy("all-except");
        public IClientProxy Client(string connectionId) => Proxy($"client:{connectionId}");
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => Proxy("clients");
        public IClientProxy Group(string groupName) => Proxy($"group:{groupName}");
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => Proxy($"group:{groupName}");
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => Proxy($"groups:{string.Join(',', groupNames)}");
        public IClientProxy User(string userId) => Proxy($"user:{userId}");
        public IClientProxy Users(IReadOnlyList<string> userIds) => Proxy("users");
    }

    private sealed class RecordingProxy(string target, ConcurrentQueue<HubSend> sends) : IClientProxy
    {
        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
        {
            sends.Enqueue(new HubSend(target, method, args));
            return Task.CompletedTask;
        }
    }

    private sealed class NoopGroupManager : IGroupManager
    {
        public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
