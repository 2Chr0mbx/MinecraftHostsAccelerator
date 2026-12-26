using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows.Forms;

[assembly: AssemblyTitle("Minecraft Hosts Accelerator")]
[assembly: AssemblyDescription("Minecraft hosts latency tester and hosts editor for the UsbEAm 3.62 Minecraft rule")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("")]
[assembly: AssemblyProduct("MinecraftHostsAccelerator")]
[assembly: AssemblyCopyright("")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]
[assembly: ComVisible(false)]
[assembly: AssemblyVersion("1.0.0.1")]
[assembly: AssemblyFileVersion("1.0.0.1")]

namespace MinecraftHostsAccelerator
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;

            AppOptions options;
            try
            {
                options = AppOptions.Parse(args);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "启动参数错误：\n\n" + ex.Message,
                    "Minecraft Hosts Accelerator",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            try
            {
                Application.Run(new MainForm(options));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "程序遇到无法恢复的错误：\n\n" + ex.Message,
                    "Minecraft Hosts Accelerator",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static void OnThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            MessageBox.Show(
                "程序遇到未处理的错误：\n\n" + e.Exception.Message,
                "Minecraft Hosts Accelerator",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        public static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
