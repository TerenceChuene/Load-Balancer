using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

public class LoadBalancerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ServerPool _serverPool;
    private readonly HttpMessageInvoker _httpClient;

    public LoadBalancerMiddleware(RequestDelegate next, ServerPool serverPool)
    {
        _next = next;
        _serverPool = serverPool;
        
        // HttpMessageInvoker is lightweight and doesn't track state/cookies
        _httpClient = new HttpMessageInvoker(new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false
        });
    }

    public async Task InvokeAsync(HttpContext context)
    {
        int attempts = 0;
        const int maxAttempts = 3;

        while (attempts < maxAttempts)
        {
            var peer = _serverPool.GetNextPeer();
            if (peer == null) break; // No peers available

            try
            {
                // 1. Construct the target URL
                var targetUri = new Uri(peer.Url, context.Request.Path + context.Request.QueryString);
                var requestMessage = new HttpRequestMessage(new HttpMethod(context.Request.Method), targetUri);

                // Note: For a production proxy, you would copy request headers and the body stream here.
                
                // 2. Forward the request
                var response = await _httpClient.SendAsync(requestMessage, context.RequestAborted);

                // 3. Return the response to the client
                context.Response.StatusCode = (int)response.StatusCode;
                await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
                
                return; // Success, exit middleware
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{peer.Url.Host}] {ex.Message}");
                
                // Mark as dead and increment attempts
                peer.IsAlive = false;
                attempts++;
                
                await Task.Delay(10); // Small delay before retrying
            }
        }

        // If we reach here, all attempts failed or no peers were found
        context.Response.StatusCode = 503;
        await context.Response.WriteAsync("Service not available");
    }
}