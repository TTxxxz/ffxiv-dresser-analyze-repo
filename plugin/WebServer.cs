using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ffxiv_dresser_analyze_client
{
    internal sealed class WebServer : IDisposable
    {
        private const string HtmlResourceName = "ffxiv-dresser-analyze.web";

        private readonly StaticData staticData;
        private readonly DresserData dresserData;
        private readonly byte[] html;
        private readonly object dataGate = new();
        private readonly object iconGate = new();
        private readonly CancellationTokenSource cts = new();
        private TcpListener? listener;
        private bool disposed;

        public string BaseUrl { get; private set; } = "";
        public int Port { get; private set; }

        public WebServer(StaticData staticData, DresserData dresserData)
        {
            this.staticData = staticData;
            this.dresserData = dresserData;
            html = LoadHtml();
        }

        private static byte[] LoadHtml()
        {
            var dir = Path.GetDirectoryName(typeof(WebServer).Assembly.Location);
            if (!string.IsNullOrEmpty(dir))
            {
                var externalPath = Path.Combine(dir, HtmlResourceName);
                if (File.Exists(externalPath))
                    return File.ReadAllBytes(externalPath);
            }

            using var stream = typeof(WebServer).Assembly.GetManifestResourceStream(HtmlResourceName);
            if (stream is null)
                throw new FileNotFoundException(
                    "未找到网页资源 ffxiv-dresser-analyze.web；请确认构建时已生成 web/dist/index.html，或将该文件放在插件同目录。");

            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }

        public void Start()
        {
            for (var port = 8014; port <= 8034; port++)
            {
                var candidate = new TcpListener(IPAddress.Loopback, port);
                try
                {
                    candidate.Start();
                    listener = candidate;
                    Port = port;
                    BaseUrl = $"http://127.0.0.1:{port}/";
                    var activeListener = candidate;
                    _ = Task.Run(() => AcceptLoopAsync(activeListener, cts.Token));
                    return;
                }
                catch (SocketException)
                {
                    try { candidate.Stop(); } catch { }
                }
            }
            throw new InvalidOperationException("无法在 8014-8034 端口之间启动本地网页服务。");
        }

        private async Task AcceptLoopAsync(TcpListener activeListener, CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await activeListener.AcceptTcpClientAsync(token);
                }
                catch (OperationCanceledException) { break; }
                catch (ObjectDisposedException) { break; }
                catch (SocketException)
                {
                    if (token.IsCancellationRequested) break;
                    continue;
                }
                _ = Task.Run(() => HandleClientAsync(client, token), CancellationToken.None);
            }
        }

        private async Task HandleClientAsync(TcpClient client, CancellationToken token)
        {
            using (client)
            {
                try
                {
                    client.NoDelay = true;
                    using var stream = client.GetStream();
                    using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 8192, leaveOpen: true);
                    var requestLine = await reader.ReadLineAsync(token);
                    if (string.IsNullOrWhiteSpace(requestLine)) return;

                    var parts = requestLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 2) return;
                    var method = parts[0];
                    var target = parts[1];

                    var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    while (true)
                    {
                        var line = await reader.ReadLineAsync(token);
                        if (string.IsNullOrEmpty(line)) break;
                        var colon = line.IndexOf(':');
                        if (colon <= 0) continue;
                        var name = line[..colon].Trim();
                        var value = line[(colon + 1)..].Trim();
                        headers[name] = value;
                    }

                    if (method.Equals("OPTIONS", StringComparison.OrdinalIgnoreCase))
                    {
                        await WriteResponseAsync(stream, 204, "No Content", [], null, CorsHeaders(), token);
                        return;
                    }
                    if (!method.Equals("GET", StringComparison.OrdinalIgnoreCase))
                    {
                        await WriteResponseAsync(stream, 405, "Method Not Allowed", [], null, CorsHeaders(), token);
                        return;
                    }

                    var path = target;
                    var query = path.IndexOf('?');
                    if (query >= 0) path = path[..query];
                    if (Uri.TryCreate(path, UriKind.Absolute, out var absolute) &&
                        (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
                    {
                        path = absolute.AbsolutePath;
                    }

                    if (path == "/data/dresser")
                    {
                        int status;
                        byte[] body;
                        string? contentType;
                        var extra = new List<(string, string)>(CorsHeaders());
                        lock (dataGate)
                        {
                            dresserData.Read();
                            if (headers.TryGetValue("If-Modified-Since", out var since) &&
                                since == dresserData.LastModified)
                            {
                                status = 304;
                                body = [];
                                contentType = null;
                                extra.Add(("X-Not-Modified", "Not Modified"));
                            }
                            else
                            {
                                status = 200;
                                contentType = "application/json; charset=utf-8";
                                if (dresserData.Loaded)
                                {
                                    body = dresserData.Json(staticData.OutfitSetItemIds);
                                    extra.Add(("X-Data-Loaded", "true"));
                                    extra.Add(("Last-Modified", dresserData.LastModified));
                                }
                                else
                                {
                                    body = [0x5b, 0x5d];
                                    extra.Add(("X-Data-Loaded", "false"));
                                }
                                extra.Add(("Cache-Control", "max-age=0"));
                            }
                        }
                        await WriteResponseAsync(stream, status, status == 304 ? "Not Modified" : "OK", body, contentType, extra, token);
                        return;
                    }

                    if (path == "/data/cabinet")
                    {
                        int status;
                        byte[] body;
                        var extra = new List<(string, string)>(CorsHeaders());
                        lock (dataGate)
                        {
                            dresserData.Read();
                            if (dresserData.CabinetLoaded && dresserData.LastCabinetModified != null &&
                                headers.TryGetValue("If-Modified-Since", out var since) &&
                                since == dresserData.LastCabinetModified)
                            {
                                status = 304;
                                body = [];
                                extra.Add(("X-Not-Modified", "Not Modified"));
                            }
                            else
                            {
                                status = 200;
                                body = dresserData.CabinetJson;
                                extra.Add(("Cache-Control", "max-age=0"));
                                if (dresserData.CabinetLoaded && dresserData.LastCabinetModified != null)
                                    extra.Add(("Last-Modified", dresserData.LastCabinetModified));
                            }
                        }
                        await WriteResponseAsync(stream, status, status == 304 ? "Not Modified" : "OK", body, status == 200 ? "application/json; charset=utf-8" : null, extra, token);
                        return;
                    }

                    if (path == "/")
                    {
                        var extra = new List<(string, string)>(CorsHeaders())
                        {
                            ("Cache-Control", "no-store, no-cache, must-revalidate"),
                        };
                        await WriteResponseAsync(stream, 200, "OK", html, "text/html; charset=utf-8", extra, token);
                        return;
                    }

                    if (path.StartsWith("/icon/", StringComparison.Ordinal))
                    {
                        var hq = path.EndsWith("hq", StringComparison.Ordinal);
                        var end = path.Length - (hq ? 2 : 0);
                        byte[]? pixels = null;
                        if (end >= 6 && uint.TryParse(path[6..end], out var id))
                        {
                            lock (iconGate)
                            {
                                pixels = staticData.GetIcon(id, hq);
                            }
                        }

                        if (pixels != null)
                        {
                            var body = new byte[StaticData.BmpHeader.Length + pixels.Length];
                            StaticData.BmpHeader.CopyTo(body, 0);
                            pixels.CopyTo(body, StaticData.BmpHeader.Length);
                            var extra = new List<(string, string)>(CorsHeaders())
                            {
                                ("Cache-Control", "max-age=86400"),
                            };
                            await WriteResponseAsync(stream, 200, "OK", body, "image/bmp", extra, token);
                        }
                        else
                        {
                            await WriteResponseAsync(stream, 404, "Not Found", [], null, CorsHeaders(), token);
                        }
                        return;
                    }

                    if (staticData.Jsons.TryGetValue(path, out var json))
                    {
                        await WriteResponseAsync(stream, 200, "OK", json, "application/json; charset=utf-8", CorsHeaders(), token);
                        return;
                    }

                    await WriteResponseAsync(stream, 404, "Not Found", [], null, CorsHeaders(), token);
                }
                catch (OperationCanceledException)
                {
                }
                catch
                {
                    // 单个连接出错不影响插件和其他请求。
                }
            }
        }

        private static List<(string Name, string Value)> CorsHeaders() =>
        [
            ("Access-Control-Allow-Origin", "*"),
            ("Access-Control-Allow-Methods", "GET, OPTIONS"),
            ("Access-Control-Allow-Headers", "Content-Type"),
        ];

        private static async Task WriteResponseAsync(
            NetworkStream stream,
            int status,
            string reason,
            byte[] body,
            string? contentType,
            IEnumerable<(string Name, string Value)> headers,
            CancellationToken token)
        {
            var builder = new StringBuilder();
            builder.Append("HTTP/1.1 ").Append(status).Append(' ').Append(reason).Append("\r\n");
            builder.Append("Connection: close\r\n");
            if (contentType != null)
                builder.Append("Content-Type: ").Append(contentType).Append("\r\n");
            foreach (var (name, value) in headers)
                builder.Append(name).Append(": ").Append(value).Append("\r\n");
            builder.Append("Content-Length: ").Append(body.Length).Append("\r\n\r\n");

            var headerBytes = Encoding.ASCII.GetBytes(builder.ToString());
            await stream.WriteAsync(headerBytes, token);
            if (body.Length > 0)
                await stream.WriteAsync(body, token);
            await stream.FlushAsync(token);
        }

        public void Stop()
        {
            try { cts.Cancel(); } catch { }
            try { listener?.Stop(); } catch { }
            listener = null;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Stop();
            cts.Dispose();
        }
    }
}
