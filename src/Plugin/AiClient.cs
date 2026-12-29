using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace VikingCoach
{
    /// <summary>
    /// Nơi DUY NHẤT trong mod được dùng mạng. Chỉ gửi khi người chơi đã đồng ý với nhà cung cấp và bấm gửi.
    /// Chạy trên luồng riêng; kết quả lấy ra bằng Poll() từ luồng chính.
    /// </summary>
    public sealed class AiClient
    {
        public sealed class Result { public int Status; public string Body = ""; /// <summary>Số giây máy chủ bảo chờ; 0 nếu không nói.</summary>
            public float RetryAfter; public bool Ok => Status == 200; }

        sealed class Job { public volatile Result Result; public volatile bool Cancelled; }
        Job _job;

        public bool Busy => _job != null;

        public void Send(string url, string key, string body, string keyHeader = "")
        {
            var job = _job = new Job();
            var thread = new Thread(() =>
            {
                var r = Execute(url, key, body, keyHeader);
                if (!job.Cancelled) job.Result = r;
            }) { IsBackground = true, Name = "VikingCoach AI" };
            thread.Start();
        }

        public void Cancel() { if (_job != null) _job.Cancelled = true; _job = null; }

        public Result Poll()
        {
            var r = _job?.Result;
            if (r != null) _job = null;
            return r;
        }

        static Result Execute(string url, string key, string body, string keyHeader)
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = body == null ? "GET" : "POST";
                req.Timeout = req.ReadWriteTimeout = 90000;
                req.UserAgent = "VikingCoach/" + Plugin.Version;
                // Không đi theo chuyển hướng, để key không bị gửi sang máy chủ khác.
                req.AllowAutoRedirect = false;
                if (key.Length > 0)
                {
                    if (keyHeader.Length > 0) req.Headers[keyHeader] = key; else req.Headers["Authorization"] = "Bearer " + key;
                }
                if (body != null)
                {
                    var bytes = Encoding.UTF8.GetBytes(body);
                    req.ContentType = "application/json";
                    req.ContentLength = bytes.Length;
                    using (var s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
                }
                using (var res = (HttpWebResponse)req.GetResponse()) return Read(res);
            }
            catch (WebException e) when (e.Response is HttpWebResponse res)
            {
                using (res) return Read(res);
            }
            catch (Exception)
            {
                // Mọi lỗi trên luồng phụ đều phải dừng ở đây, nếu không sẽ kéo sập game.
                return new Result { Status = 0 };
            }
        }

        static Result Read(HttpWebResponse res)
        {
            const int limit = 4 * 1024 * 1024;
            using (var stream = res.GetResponseStream())
            using (var buffer = new MemoryStream())
            {
                var chunk = new byte[16384];
                int n;
                while (buffer.Length < limit && (n = stream.Read(chunk, 0, chunk.Length)) > 0) buffer.Write(chunk, 0, n);
                return new Result { Status = (int)res.StatusCode, Body = Encoding.UTF8.GetString(buffer.ToArray()), RetryAfter = float.TryParse(res.Headers["Retry-After"], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var wait) ? wait : 0 };
            }
        }
    }
}
