using System.Net;
using System.Net.Sockets;
using System.Text;

namespace StudentTasker.Tests.Support;

public sealed record RecordedRequest(string Method, string PathAndQuery, string Body);

/// <summary>
/// Мінімальний фальшивий HTTP-сервер для перевірки клієнта: повертає заздалегідь
/// задані відповіді та запам'ятовує запити, які надіслав клієнт.
/// </summary>
public sealed class FakeApiServer : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly Dictionary<string, (int Status, string ContentType, byte[] Body)> _routes = new();
    private readonly List<RecordedRequest> _requests = [];
    private readonly object _lock = new();

    public string BaseUrl { get; }

    public FakeApiServer()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();

        BaseUrl = $"http://127.0.0.1:{port}";
        _listener.Prefixes.Add(BaseUrl + "/");
        _listener.Start();
        _ = Task.Run(ListenAsync);
    }

    public IReadOnlyList<RecordedRequest> Requests
    {
        get { lock (_lock) return _requests.ToList(); }
    }

    public void OnJson(string method, string pathAndQuery, int status, string json) =>
        _routes[$"{method} {pathAndQuery}"] = (status, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(json));

    public void OnBytes(string method, string pathAndQuery, int status, string contentType, byte[] body) =>
        _routes[$"{method} {pathAndQuery}"] = (status, contentType, body);

    private async Task ListenAsync()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception) when (!_listener.IsListening)
            {
                break;
            }
            catch (HttpListenerException)
            {
                break;
            }

            string body;
            using (var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8))
                body = await reader.ReadToEndAsync();

            var method = context.Request.HttpMethod;
            var pathAndQuery = context.Request.Url!.PathAndQuery;
            lock (_lock) _requests.Add(new RecordedRequest(method, pathAndQuery, body));

            var (status, contentType, payload) = _routes.TryGetValue($"{method} {pathAndQuery}", out var route)
                ? route
                : (404, "application/json; charset=utf-8",
                    Encoding.UTF8.GetBytes("""{"code":"not_stubbed","message":"no stub for request"}"""));

            context.Response.StatusCode = status;
            context.Response.ContentType = contentType;
            context.Response.ContentLength64 = payload.Length;
            await context.Response.OutputStream.WriteAsync(payload);
            context.Response.Close();
        }
    }

    public void Dispose() => _listener.Close();
}