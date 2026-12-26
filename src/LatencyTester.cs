using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace MinecraftHostsAccelerator
{
    public sealed class LatencyResult
    {
        public string Ip { get; set; }
        public int Index { get; set; }
        public bool Success { get; set; }
        public int LatencyMs { get; set; }
        public string Error { get; set; }
    }

    /// <summary>
    /// Concurrent TCP-443 connect timing, using the same algorithm as the tested PowerShell version:
    /// start every candidate together, wait for each socket up to the shared timeout, then close them.
    /// </summary>
    public static class TcpLatencyTester
    {
        public static LatencyResult[] Test(string[] ips, int port, int timeoutMs)
        {
            if (ips == null) throw new ArgumentNullException("ips");
            if (timeoutMs <= 0) throw new ArgumentOutOfRangeException("timeoutMs");

            int n = ips.Length;
            LatencyResult[] results = new LatencyResult[n];
            Socket[] sockets = new Socket[n];
            Task[] tasks = new Task[n];
            Stopwatch[] watches = new Stopwatch[n];
            List<int> pending = new List<int>();

            for (int i = 0; i < n; i++)
            {
                LatencyResult result = new LatencyResult();
                result.Ip = ips[i];
                result.Index = i;
                result.Success = false;
                result.LatencyMs = -1;
                result.Error = "";
                results[i] = result;

                try
                {
                    IPAddress address;
                    if (!IPAddress.TryParse(ips[i], out address))
                    {
                        result.Error = "无效 IP";
                        continue;
                    }

                    Socket socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                    sockets[i] = socket;
                    watches[i] = Stopwatch.StartNew();
                    tasks[i] = socket.ConnectAsync(address, port);
                    pending.Add(i);
                }
                catch (Exception ex)
                {
                    result.Error = ex.Message;
                }
            }

            Stopwatch all = Stopwatch.StartNew();
            while (pending.Count > 0)
            {
                int remaining = timeoutMs - (int)all.ElapsedMilliseconds;
                if (remaining <= 0) break;

                Task[] waiting = new Task[pending.Count];
                for (int k = 0; k < pending.Count; k++) waiting[k] = tasks[pending[k]];
                int which = Task.WaitAny(waiting, remaining);
                if (which < 0) break;

                int index = pending[which];
                pending.RemoveAt(which);
                watches[index].Stop();

                if (tasks[index].Status == TaskStatus.RanToCompletion)
                {
                    results[index].Success = true;
                    results[index].LatencyMs = (int)watches[index].ElapsedMilliseconds;
                    results[index].Error = "";
                }
                else
                {
                    Exception error = tasks[index].Exception;
                    if (error != null && error.InnerException != null)
                    {
                        results[index].Error = error.InnerException.Message;
                    }
                    else
                    {
                        results[index].Error = "连接失败";
                    }
                }
            }

            foreach (int index in pending)
            {
                watches[index].Stop();
                results[index].Success = false;
                results[index].LatencyMs = -1;
                results[index].Error = "超时";

                // Observe any exception raised when the socket is closed below.
                Task pendingTask = tasks[index];
                if (pendingTask != null)
                {
                    pendingTask.ContinueWith(
                        delegate(Task t) { if (t.Exception != null) { /* observed */ } },
                        TaskContinuationOptions.OnlyOnFaulted);
                }
            }

            for (int i = 0; i < n; i++)
            {
                if (sockets[i] != null)
                {
                    try { sockets[i].Close(); } catch { }
                }
            }

            return results;
        }
    }
}
