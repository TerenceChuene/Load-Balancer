using System.Net.Sockets;
using Microsoft.Extensions.Hosting;

public class HealthCheckService : BackgroundService
{
    private readonly ServerPool _serverPool;

    public HealthCheckService(ServerPool serverPool)
    {
        _serverPool = serverPool;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            foreach (var backend in _serverPool.Backends)
            {
                bool alive = await IsBackendAliveAsync(backend.Url);
                backend.IsAlive = alive;
                Console.WriteLine($"{backend.Url} [{(alive ? "up" : "down")}]");
            }
            
            // Wait 20 seconds before the next check
            await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
        }
    }

    private async Task<bool> IsBackendAliveAsync(Uri url)
    {
        try
        {
            using var tcpClient = new TcpClient();
            var connectTask = tcpClient.ConnectAsync(url.Host, url.Port);
            
            // Timeout after 2 seconds
            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(2));
            
            // Check if connection succeeded before the timeout
            if (await Task.WhenAny(connectTask, timeoutTask) == connectTask)
            {
                return tcpClient.Connected;
            }
            return false;
        }
        catch
        {
            return false;
        }
    }
}