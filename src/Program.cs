using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("ScreenOff - 一键息屏")]
[assembly: AssemblyDescription("Bounded, input-aware monitor power-off utility")]
[assembly: AssemblyCompany("ScreenOff")]
[assembly: AssemblyProduct("ScreenOff")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace ScreenOff
{
    internal static class Program
    {
        internal static string DefaultReport
        { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScreenOff", "last-report.txt"); } }

        [STAThread]
        private static int Main(string[] args)
        {
            Options options = null;
            try
            {
                options = Options.Parse(args);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                if (options.Help)
                {
                    MessageBox.Show(HelpText, "一键息屏 2.0", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }
                if (options.SelfTest)
                {
                    WriteReport(options.Report ?? DefaultReport, Tests.Run());
                    return 0;
                }
                if (options.Settings && !ShowSettings(options)) return 0;
                using (Mutex mutex = new Mutex(false, @"Local\ScreenOff.Standalone.v2"))
                {
                    bool owned;
                    try { owned = mutex.WaitOne(0); } catch (AbandonedMutexException) { owned = true; }
                    if (!owned) return 0;
                    try { return Run(options); }
                    finally { mutex.ReleaseMutex(); }
                }
            }
            catch (Exception ex)
            {
                string path = options != null && options.Report != null ? options.Report : DefaultReport;
                try { WriteReport(path, "FAIL\r\n" + ex); } catch { }
                if (options == null || options.Report == null)
                    MessageBox.Show("息屏未完成：" + ex.Message + "\r\n\r\n诊断记录：" + path,
                        "一键息屏", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
        }

        private static int Run(Options options)
        {
            using (PowerObserver observer = new PowerObserver())
            {
                WindowsHost host = new WindowsHost(observer);
                host.Wait(150);
                StringBuilder report = new StringBuilder();
                report.AppendLine("ScreenOff 2.0.0");
                report.AppendLine("OS: " + Environment.OSVersion);
                report.AppendLine("64-bit OS: " + Environment.Is64BitOperatingSystem);
                report.AppendLine("Power notifications registered: " + observer.Registered);
                report.AppendLine("Initial display state: " + observer.State);
                string result = "diagnose-only";
                bool passed = true;
                if (!options.Diagnose)
                {
                    if (options.TestCycle)
                    {
                        // ThreadPool watchdog stays runnable even while a native request is waiting.
                        using (System.Threading.Timer wake = new System.Threading.Timer(
                            delegate { Native.Wake(); }, null, 8000, Timeout.Infinite))
                        {
                            try
                            {
                                result = Workflow.Run(host, options);
                                if (observer.SawOff) host.Wait(2500);
                            }
                            finally { Native.Wake(); }
                            long end = host.Milliseconds + 2500;
                            while (!observer.SawOnAfterOff && host.Milliseconds < end) host.Wait(50);
                        }
                        passed = observer.SawOff && observer.SawOnAfterOff;
                    }
                    else result = Workflow.Run(host, options);
                }
                report.AppendLine("Result: " + result);
                report.AppendLine("Observed display off: " + observer.SawOff);
                report.AppendLine("Observed wake after off: " + observer.SawOnAfterOff);
                foreach (string request in host.Requests) report.AppendLine("Request: " + request);
                foreach (string item in observer.Events) report.AppendLine(item);
                report.AppendLine(passed ? "PASS" : "FAIL: Windows did not report both off and wake transitions.");
                if (options.Report != null || options.Diagnose || options.TestCycle || result == "request-sent-unconfirmed")
                    WriteReport(options.Report ?? DefaultReport, report.ToString());
                return passed ? 0 : 2;
            }
        }

        internal static void WriteReport(string path, string text)
        {
            string full = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllText(full, text, new UTF8Encoding(true));
        }

        private static bool ShowSettings(Options options)
        {
            using (Form form = new Form())
            using (Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
            {
                form.Text = "一键息屏";
                form.Icon = icon;
                form.ClientSize = new Size(390, 225);
                form.Font = new Font("Microsoft YaHei UI", 10);
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.StartPosition = FormStartPosition.CenterScreen;
                Label title = new Label { Text = "关闭显示器，后台任务继续运行", AutoSize = true, Location = new Point(22, 22) };
                Label delayLabel = new Label { Text = "延迟（秒）", AutoSize = true, Location = new Point(22, 70) };
                NumericUpDown delay = new NumericUpDown { Minimum = 0, Maximum = 3600, Value = options.DelaySeconds, Location = new Point(150, 67), Width = 100 };
                CheckBox lockBox = new CheckBox { Text = "息屏前锁定电脑", AutoSize = true, Location = new Point(22, 110), Checked = options.LockScreen };
                Button start = new Button { Text = "开始息屏", DialogResult = DialogResult.OK, Location = new Point(245, 165), Size = new Size(120, 36) };
                Button cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(145, 165), Size = new Size(88, 36) };
                form.Controls.AddRange(new Control[] { title, delayLabel, delay, lockBox, start, cancel });
                form.AcceptButton = start;
                form.CancelButton = cancel;
                if (form.ShowDialog() != DialogResult.OK) return false;
                options.DelaySeconds = (int)delay.Value;
                options.LockScreen = lockBox.Checked;
                return true;
            }
        }

        private const string HelpText = "双击 EXE 或桌面快捷方式即可息屏。\r\n"
            + "默认等待输入静止约 0.8 秒，最多等待 10 秒。移动鼠标或按键可唤醒。\r\n\r\n"
            + "--settings     打开操作面板\r\n--delay 5      延迟 5 秒\r\n--lock          息屏前锁屏\r\n"
            + "--idle-ms 800  输入静稳时间（200–5000 毫秒）\r\n--diagnose     只检查环境，不息屏\r\n"
            + "--self-test    自动逻辑与超时测试，不息屏\r\n--test-cycle   真实息屏并自动唤醒测试\r\n"
            + "--report 路径  保存诊断报告\r\n\r\n仅关闭显示器；系统仍按原有电源计划决定是否睡眠。";
    }
}
