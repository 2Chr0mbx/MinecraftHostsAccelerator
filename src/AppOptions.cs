using System;
using System.Globalization;
using System.IO;

namespace MinecraftHostsAccelerator
{
    public sealed class AppOptions
    {
        public string HostsPath { get; set; }
        public string BackupRoot { get; set; }
        public int TimeoutMs { get; set; }

        public AppOptions()
        {
            string system = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            HostsPath = Path.Combine(system, @"drivers\etc\hosts");
            BackupRoot = Path.Combine(localAppData, @"MinecraftHostsAccelerator\backups");
            TimeoutMs = RuleData.DefaultTimeoutMs;
        }

        public static AppOptions Parse(string[] args)
        {
            AppOptions options = new AppOptions();
            if (args == null) return options;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                string name;
                string inlineValue;
                SplitArgument(arg, out name, out inlineValue);

                if (name.Equals("--hosts-path", StringComparison.OrdinalIgnoreCase))
                {
                    options.HostsPath = RequirePath(name, inlineValue, args, ref i);
                }
                else if (name.Equals("--backup-dir", StringComparison.OrdinalIgnoreCase))
                {
                    options.BackupRoot = RequirePath(name, inlineValue, args, ref i);
                }
                else if (name.Equals("--timeout-ms", StringComparison.OrdinalIgnoreCase))
                {
                    string text = inlineValue;
                    if (text == null)
                    {
                        if (i + 1 >= args.Length) throw new ArgumentException("参数 " + name + " 需要超时毫秒数。");
                        text = args[++i];
                    }

                    int timeout;
                    if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out timeout) ||
                        timeout < 100 || timeout > 10000)
                    {
                        throw new ArgumentException("超时毫秒数必须是 100 到 10000 之间的整数。");
                    }
                    options.TimeoutMs = timeout;
                }
                else
                {
                    throw new ArgumentException("未知启动参数：" + arg);
                }
            }

            return options;
        }

        private static void SplitArgument(string arg, out string name, out string inlineValue)
        {
            int equals = arg.IndexOf('=');
            if (equals >= 0)
            {
                name = arg.Substring(0, equals);
                inlineValue = arg.Substring(equals + 1);
            }
            else
            {
                name = arg;
                inlineValue = null;
            }
        }

        private static string RequirePath(string name, string inlineValue, string[] args, ref int index)
        {
            string path = inlineValue;
            if (path == null)
            {
                if (index + 1 >= args.Length) throw new ArgumentException("参数 " + name + " 需要路径。");
                path = args[++index];
            }
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("参数 " + name + " 的路径为空。");
            return Path.GetFullPath(path);
        }
    }
}
