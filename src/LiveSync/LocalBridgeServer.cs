using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;

namespace RoR2Companion.LiveSync
{
    /// <summary>
    /// Ultra-lightweight live bridge receiver supporting BOTH:
    ///   1. Localhost HTTP/JSON on 127.0.0.1:28942 (instant push)
    ///   2. Atomic file bridge (%LocalAppData%\RoR2Companion\live_bridge.json) — zero firewall popups or port conflicts!
    /// </summary>
    public class LocalBridgeServer : IDisposable
    {
        public const int DefaultPort = 28942;

        public static readonly string BridgeFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RoR2Companion",
            "live_bridge.json");

        private TcpListener _listener;
        private Thread _acceptThread;
        private Thread _filePollThread;
        private volatile bool _running;
        private DateTime _lastHeartbeatUtc;
        private DateTime _lastTcpSnapshotUtc;
        private DateTime _lastFileWriteUtc;

        public event Action<LiveRunSnapshot> SnapshotReceived;
        public event Action HeartbeatReceived;

        public bool IsConnected
        {
            get { return (DateTime.UtcNow - _lastHeartbeatUtc).TotalSeconds < 6.0; }
        }

        public bool Start()
        {
            if (_running) return true;
            _running = true;

            // Always start atomic file bridge monitor (works even with strict firewalls)
            _filePollThread = new Thread(FilePollLoop)
            {
                IsBackground = true,
                Name = "RoR2BridgeFileMonitor"
            };
            _filePollThread.Start();

            // Also attempt localhost HTTP listener on 127.0.0.1:28942
            try
            {
                _listener = new TcpListener(IPAddress.Loopback, DefaultPort);
                _listener.Start();
                _acceptThread = new Thread(AcceptLoop)
                {
                    IsBackground = true,
                    Name = "RoR2BridgeListener"
                };
                _acceptThread.Start();
            }
            catch
            {
                // Port unavailable or blocked — atomic file bridge continues seamlessly!
            }
            return true;
        }

        private void FilePollLoop()
        {
            while (_running)
            {
                try
                {
                    // When TCP instant push is active, skip filesystem polling completely (zero disk syscalls!)
                    double msSinceTcp = (DateTime.UtcNow - _lastTcpSnapshotUtc).TotalMilliseconds;
                    if (msSinceTcp < 3000.0)
                    {
                        Thread.Sleep(500);
                        continue;
                    }

                    if (File.Exists(BridgeFilePath))
                    {
                        DateTime wt = File.GetLastWriteTimeUtc(BridgeFilePath);
                        if (wt > _lastFileWriteUtc && (DateTime.UtcNow - wt).TotalSeconds < 10.0)
                        {
                            _lastFileWriteUtc = wt;
                            string json = File.ReadAllText(BridgeFilePath, Encoding.UTF8);
                            ProcessSnapshotJson(json);
                        }
                    }
                }
                catch { }
                Thread.Sleep(120);
            }
        }

        public bool ProcessSnapshotJson(string json)
        {
            BridgeSnapshotPayload payload = DeserializePayload(json);
            if (payload == null) return false;
            _lastHeartbeatUtc = DateTime.UtcNow;
            if (HeartbeatReceived != null) HeartbeatReceived();
            LiveRunSnapshot snap = RoR2InternalMapper.ConvertBridgePayload(payload);
            if (SnapshotReceived != null) SnapshotReceived(snap);
            return true;
        }

        private void AcceptLoop()
        {
            while (_running)
            {
                try
                {
                    TcpClient client = _listener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(delegate { HandleClient(client); });
                }
                catch
                {
                    if (!_running) break;
                    Thread.Sleep(50);
                }
            }
        }

        private void HandleClient(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 2000;
                    client.SendTimeout = 2000;
                    using (NetworkStream ns = client.GetStream())
                    {
                        byte[] headerBuf = ReadHeadersAndBody(ns);
                        if (headerBuf == null || headerBuf.Length == 0) return;

                        string raw = Encoding.UTF8.GetString(headerBuf);
                        int splitIdx = raw.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                        string headerPart = splitIdx >= 0 ? raw.Substring(0, splitIdx) : raw;
                        string bodyPart = splitIdx >= 0 ? raw.Substring(splitIdx + 4) : "";

                        string firstLine = headerPart.Split('\n')[0].Trim();

                        if (firstLine.StartsWith("GET /ping", StringComparison.OrdinalIgnoreCase))
                        {
                            _lastHeartbeatUtc = DateTime.UtcNow;
                            if (HeartbeatReceived != null) HeartbeatReceived();
                            WriteHttpResponse(ns, 200, "{\"ok\":true,\"app\":\"RoR2Companion\"}");
                            return;
                        }

                        if (firstLine.StartsWith("POST /snapshot", StringComparison.OrdinalIgnoreCase))
                        {
                            if (ProcessSnapshotJson(bodyPart))
                            {
                                _lastTcpSnapshotUtc = DateTime.UtcNow;
                                WriteHttpResponse(ns, 200, "{\"ok\":true}");
                            }
                            else
                            {
                                WriteHttpResponse(ns, 400, "{\"ok\":false,\"error\":\"invalid_json\"}");
                            }
                            return;
                        }

                        WriteHttpResponse(ns, 404, "{\"ok\":false}");
                    }
                }
                catch { }
            }
        }

        private static byte[] ReadHeadersAndBody(NetworkStream ns)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] chunk = new byte[4096];
                int contentLength = -1;
                int headerEnd = -1;

                while (true)
                {
                    int read = ns.Read(chunk, 0, chunk.Length);
                    if (read <= 0) break;
                    ms.Write(chunk, 0, read);

                    if (headerEnd < 0)
                    {
                        byte[] current = ms.ToArray();
                        headerEnd = FindHeaderEnd(current);
                        if (headerEnd >= 0)
                        {
                            string hdrText = Encoding.ASCII.GetString(current, 0, headerEnd);
                            contentLength = ParseContentLength(hdrText);
                            int bodySoFar = current.Length - (headerEnd + 4);
                            if (contentLength <= 0 || bodySoFar >= contentLength)
                                break;
                        }
                    }
                    else
                    {
                        int bodySoFar = (int)ms.Length - (headerEnd + 4);
                        if (bodySoFar >= contentLength) break;
                    }

                    if (ms.Length > 512 * 1024) break; // safety cap 512KB
                }

                return ms.ToArray();
            }
        }

        private static int FindHeaderEnd(byte[] data)
        {
            for (int i = 0; i <= data.Length - 4; i++)
            {
                if (data[i] == '\r' && data[i + 1] == '\n' && data[i + 2] == '\r' && data[i + 3] == '\n')
                    return i;
            }
            return -1;
        }

        private static int ParseContentLength(string headers)
        {
            string[] lines = headers.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                {
                    int len;
                    if (int.TryParse(lines[i].Substring(15).Trim(), out len))
                        return len;
                }
            }
            return 0;
        }

        private static BridgeSnapshotPayload DeserializePayload(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json.Trim());
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(BridgeSnapshotPayload));
                    return ser.ReadObject(ms) as BridgeSnapshotPayload;
                }
            }
            catch
            {
                return null;
            }
        }

        private static void WriteHttpResponse(NetworkStream ns, int statusCode, string jsonBody)
        {
            string statusText = statusCode == 200 ? "OK" : (statusCode == 400 ? "Bad Request" : "Not Found");
            byte[] bodyBytes = Encoding.UTF8.GetBytes(jsonBody);
            string header = string.Format(
                "HTTP/1.1 {0} {1}\r\nContent-Type: application/json\r\nContent-Length: {2}\r\nConnection: close\r\n\r\n",
                statusCode, statusText, bodyBytes.Length);
            byte[] headerBytes = Encoding.ASCII.GetBytes(header);
            ns.Write(headerBytes, 0, headerBytes.Length);
            ns.Write(bodyBytes, 0, bodyBytes.Length);
            ns.Flush();
        }

        public void Dispose()
        {
            _running = false;
            try { if (_listener != null) _listener.Stop(); } catch { }
        }
    }
}
