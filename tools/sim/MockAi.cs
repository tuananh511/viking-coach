using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using VikingCoach.Core.Ai;

/// <summary>Máy chủ AI giả trên localhost, trả lời theo kịch bản. Dùng để thử cả đường mạng thật của mod mà không cần key.</summary>
sealed class MockAi : IDisposable
{
    readonly HttpListener _listener = new HttpListener();
    public volatile int DelayMs, RetryAfter;
    public readonly string Url;
    public readonly Queue<(int status, string body)> Replies = new Queue<(int, string)>();
    public readonly List<(string path, string auth, string body)> Requests = new List<(string, string, string)>();

    public MockAi()
    {
        var port = 20000 + Environment.ProcessId % 20000;
        Url = $"http://localhost:{port}/v1";
        _listener.Prefixes.Add($"http://localhost:{port}/");
        _listener.Start();
        new Thread(() =>
        {
            try
            {
                while (true)
                {
                    var c = _listener.GetContext();
                    var body = new StreamReader(c.Request.InputStream, Encoding.UTF8).ReadToEnd();
                    (int status, string body) r;
                    lock (Replies)
                    {
                        Requests.Add((c.Request.Url.AbsolutePath, c.Request.Headers["Authorization"] ?? "", body));
                        r = Replies.Count > 0 ? Replies.Dequeue() : (500, "");
                    }
                    Thread.Sleep(DelayMs);
                    var bytes = Encoding.UTF8.GetBytes(r.body);
                    c.Response.StatusCode = r.status;
                    if (r.status == 429 && RetryAfter > 0) c.Response.Headers["Retry-After"] = RetryAfter.ToString();
                    c.Response.OutputStream.Write(bytes, 0, bytes.Length);
                    c.Response.Close();
                }
            }
            catch (Exception e) when (e is HttpListenerException || e is ObjectDisposedException) { }
        }) { IsBackground = true }.Start();
    }

    public void Say(string text) => Replies.Enqueue((200, Wrap(new Dictionary<string, object> { ["role"] = "assistant", ["content"] = text })));

    public void Call(params (string name, object args)[] calls) => Replies.Enqueue((200, Wrap(new Dictionary<string, object>
    {
        ["role"] = "assistant", ["content"] = null,
        ["tool_calls"] = calls.Select((c, i) => new Dictionary<string, object>
        {
            ["id"] = "call_" + i, ["type"] = "function", ["function"] = new Dictionary<string, object> { ["name"] = c.name, ["arguments"] = MiniJson.Write(c.args) }
        }).ToList()
    })));

    static string Wrap(object message) => MiniJson.Write(new Dictionary<string, object> { ["choices"] = new[] { new Dictionary<string, object> { ["message"] = message } } });
    public void Dispose() => _listener.Close();
}
