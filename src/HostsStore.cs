using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;

namespace MinecraftHostsAccelerator
{
    public sealed class HostsOperationResult
    {
        public bool Changed { get; set; }
        public bool DnsFlushed { get; set; }
        public string DnsWarning { get; set; }
        public string Ip { get; set; }
        public int ReplacedCount { get; set; }
        public int RemovedCount { get; set; }
        public int WrittenCount { get; set; }
        public string BackupPath { get; set; }
    }

    /// <summary>
    /// hosts reading, editing, backup, verification and DNS flushing. This is the same logic as the
    /// PowerShell version: remove old MC_ACCEL lines and existing mappings for the 9 domains, add one
    /// MC_ACCEL line per domain, back up the original file, then flush the DNS cache.
    /// </summary>
    public static class HostsStore
    {
        private static readonly HashSet<string> DomainSet =
            new HashSet<string>(RuleData.Domains, StringComparer.OrdinalIgnoreCase);

        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static HostsOperationResult Apply(string hostsPath, string bestIp, string backupRoot)
        {
            if (string.IsNullOrEmpty(hostsPath)) throw new ArgumentException("hosts 文件路径为空。", "hostsPath");
            if (string.IsNullOrEmpty(backupRoot)) throw new ArgumentException("备份目录为空。", "backupRoot");

            IPAddress parsed;
            if (string.IsNullOrWhiteSpace(bestIp) || !IPAddress.TryParse(bestIp, out parsed))
            {
                throw new ArgumentException("要应用的 IP 地址无效：" + bestIp, "bestIp");
            }

            string originalText = ReadText(hostsPath);
            string[] lines = SplitLines(originalText);
            List<string> kept = new List<string>();
            int replaced = 0;

            foreach (string line in lines)
            {
                if (line.IndexOf(RuleData.Marker, StringComparison.Ordinal) >= 0 || IsTargetDomainLine(line))
                {
                    replaced++;
                }
                else
                {
                    kept.Add(line);
                }
            }

            string backupPath = CreateBackup(hostsPath, backupRoot);

            foreach (string domain in RuleData.Domains)
            {
                kept.Add(bestIp + " " + domain + " " + RuleData.Marker);
            }

            string newText = string.Join("\r\n", kept.ToArray()) + "\r\n";
            try
            {
                WriteText(hostsPath, newText);
                VerifyApplied(hostsPath, bestIp);
            }
            catch
            {
                TryRestoreFromBackup(backupPath, hostsPath);
                throw;
            }

            bool flushed;
            string warning;
            TryFlushDns(out flushed, out warning);

            HostsOperationResult result = new HostsOperationResult();
            result.Changed = true;
            result.Ip = bestIp;
            result.ReplacedCount = replaced;
            result.WrittenCount = RuleData.Domains.Length;
            result.BackupPath = backupPath;
            result.DnsFlushed = flushed;
            result.DnsWarning = warning;
            return result;
        }

        public static HostsOperationResult Rollback(string hostsPath)
        {
            if (string.IsNullOrEmpty(hostsPath)) throw new ArgumentException("hosts 文件路径为空。", "hostsPath");

            string originalText = ReadText(hostsPath);
            string[] lines = SplitLines(originalText);
            List<string> kept = new List<string>();
            int removed = 0;

            foreach (string line in lines)
            {
                if (line.IndexOf(RuleData.Marker, StringComparison.Ordinal) >= 0)
                {
                    removed++;
                }
                else
                {
                    kept.Add(line);
                }
            }

            HostsOperationResult result = new HostsOperationResult();
            result.RemovedCount = removed;
            if (removed == 0)
            {
                result.Changed = false;
                result.DnsFlushed = false;
                result.DnsWarning = "";
                return result;
            }

            string newText = string.Join("\r\n", kept.ToArray()) + "\r\n";
            WriteText(hostsPath, newText);
            VerifyRolledBack(hostsPath);

            bool flushed;
            string warning;
            TryFlushDns(out flushed, out warning);
            result.Changed = true;
            result.DnsFlushed = flushed;
            result.DnsWarning = warning;
            return result;
        }

        public static string[] SplitLines(string text)
        {
            if (string.IsNullOrEmpty(text)) return new string[0];

            if (text.EndsWith("\r\n", StringComparison.Ordinal))
            {
                text = text.Substring(0, text.Length - 2);
            }
            else if (text.EndsWith("\n", StringComparison.Ordinal) || text.EndsWith("\r", StringComparison.Ordinal))
            {
                text = text.Substring(0, text.Length - 1);
            }

            if (text.Length == 0) return new string[0];
            return text.Split(new string[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
        }

        private static string ReadText(string path)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("找不到 hosts 文件：" + path, path);
            }

            using (StreamReader reader = new StreamReader(path, Utf8NoBom, true))
            {
                return reader.ReadToEnd();
            }
        }

        private static void WriteText(string path, string text)
        {
            File.WriteAllText(path, text, Utf8NoBom);
        }

        private static bool IsTargetDomainLine(string line)
        {
            int comment = line.IndexOf('#');
            if (comment >= 0) line = line.Substring(0, comment);

            string trimmed = line.Trim();
            if (trimmed.Length == 0) return false;

            string[] parts = trimmed.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) return false;

            for (int i = 1; i < parts.Length; i++)
            {
                if (DomainSet.Contains(parts[i])) return true;
            }

            return false;
        }

        private static void VerifyApplied(string path, string ip)
        {
            string[] after = SplitLines(ReadText(path));
            int markerCount = 0;
            HashSet<string> remaining = new HashSet<string>(StringComparer.Ordinal);

            foreach (string line in after)
            {
                if (line.IndexOf(RuleData.Marker, StringComparison.Ordinal) >= 0) markerCount++;
                remaining.Add(line);
            }

            if (markerCount != RuleData.Domains.Length)
            {
                throw new IOException("hosts 写入后的标记数量校验失败。");
            }

            foreach (string domain in RuleData.Domains)
            {
                string expected = ip + " " + domain + " " + RuleData.Marker;
                if (!remaining.Contains(expected))
                {
                    throw new IOException("hosts 写入后的内容校验失败：" + domain);
                }
            }
        }

        private static void VerifyRolledBack(string path)
        {
            string[] after = SplitLines(ReadText(path));
            foreach (string line in after)
            {
                if (line.IndexOf(RuleData.Marker, StringComparison.Ordinal) >= 0)
                {
                    throw new IOException("hosts 回滚后的内容校验失败：仍有 #MC_ACCEL 记录。");
                }
            }
        }

        private static string CreateBackup(string hostsPath, string backupRoot)
        {
            Directory.CreateDirectory(backupRoot);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
            string backupPath = Path.Combine(backupRoot, "hosts_before_" + stamp + ".txt");
            int suffix = 1;

            while (File.Exists(backupPath))
            {
                backupPath = Path.Combine(backupRoot, "hosts_before_" + stamp + "_" + suffix + ".txt");
                suffix++;
            }

            File.Copy(hostsPath, backupPath, false);
            return backupPath;
        }

        private static void TryRestoreFromBackup(string backupPath, string hostsPath)
        {
            try
            {
                if (File.Exists(backupPath))
                {
                    File.Copy(backupPath, hostsPath, true);
                }
            }
            catch
            {
                // Keep the original error. The backup remains available for manual recovery.
            }
        }

        private static void TryFlushDns(out bool flushed, out string warning)
        {
            flushed = false;
            warning = "";

            try
            {
                string ipconfig = Path.Combine(Environment.SystemDirectory, "ipconfig.exe");
                if (!File.Exists(ipconfig)) ipconfig = "ipconfig.exe";

                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = ipconfig;
                info.Arguments = "/flushdns";
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                info.WindowStyle = ProcessWindowStyle.Hidden;
                info.RedirectStandardOutput = true;
                info.RedirectStandardError = true;

                using (Process process = Process.Start(info))
                {
                    if (process == null)
                    {
                        warning = "无法启动 ipconfig /flushdns。";
                        return;
                    }

                    string stdout = process.StandardOutput.ReadToEnd();
                    string stderr = process.StandardError.ReadToEnd();

                    if (!process.WaitForExit(10000))
                    {
                        try { process.Kill(); } catch { }
                        warning = "ipconfig /flushdns 执行超时。";
                        return;
                    }

                    process.WaitForExit();
                    if (process.ExitCode != 0)
                    {
                        string detail = !string.IsNullOrWhiteSpace(stderr) ? stderr : stdout;
                        if (!string.IsNullOrEmpty(detail)) detail = detail.Trim();
                        if (detail.Length > 400) detail = detail.Substring(0, 400);
                        warning = "ipconfig /flushdns 返回退出码 " + process.ExitCode +
                                  (detail.Length > 0 ? "：" + detail : "。");
                        return;
                    }
                }

                flushed = true;
            }
            catch (Exception ex)
            {
                warning = ex.Message;
            }
        }
    }
}
