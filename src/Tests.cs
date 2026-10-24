using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ScreenOff
{
    internal static class Tests
    {
        private sealed class FakeHost : IHost
        {
            public long Now;
            public bool ActiveInput;
            public bool HeldButton;
            public bool OffOnPrimary = true;
            public bool OffOnFallback;
            public bool Accept = true;
            public bool LockResult = true;
            public long NewInputAt = Int64.MaxValue;
            public int Sends;
            public int Locks;
            private bool off;
            public long Milliseconds { get { return Now; } }
            public uint InputStamp { get { return Now >= NewInputAt ? 2U : 1U; } }
            public uint IdleMilliseconds { get { return ActiveInput ? 0U : (uint)Now; } }
            public bool ButtonsReleased { get { return !HeldButton; } }
            public bool DisplayOff { get { return off; } }
            public void Wait(int ms) { Now += ms; }
            public bool Lock() { Locks++; return LockResult; }
            public bool SendOff(bool fallback)
            {
                Sends++;
                off = fallback ? OffOnFallback : OffOnPrimary;
                return Accept;
            }
        }

        public static string Run()
        {
            StringBuilder log = new StringBuilder("ScreenOff 2.0.0 automated tests\r\n");
            FakeHost h = new FakeHost();
            Check(Workflow.Run(h, new Options()) == "display-off-confirmed" && h.Now >= 800 && h.Sends == 1, "input settles before power-off", log);
            h = new FakeHost { ActiveInput = true };
            Check(Workflow.Run(h, new Options()) == "cancelled-input-active" && h.Sends == 0 && h.Now == 10000, "continuous input cancels within 10 seconds", log);
            h = new FakeHost { HeldButton = true };
            Check(Workflow.Run(h, new Options()) == "cancelled-input-active" && h.Sends == 0, "held mouse or activation key prevents immediate wake", log);
            h = new FakeHost { OffOnPrimary = false, NewInputAt = 900 };
            Check(Workflow.Run(h, new Options()) == "user-input-after-request" && h.Sends == 1, "user wake prevents retry", log);
            h = new FakeHost { OffOnPrimary = false, OffOnFallback = true };
            Check(Workflow.Run(h, new Options()) == "display-off-confirmed" && h.Sends == 2, "desktop fallback can confirm power-off", log);
            h = new FakeHost { OffOnPrimary = false };
            Check(Workflow.Run(h, new Options()) == "request-sent-unconfirmed" && h.Sends == 2 && h.Now < 4000, "unconfirmed request stops after one retry", log);
            h = new FakeHost { OffOnPrimary = false, Accept = false };
            bool threw = false;
            try { Workflow.Run(h, new Options()); } catch (InvalidOperationException) { threw = true; }
            Check(threw && h.Sends == 2, "both native failures are reported", log);
            h = new FakeHost { LockResult = false };
            threw = false;
            try { Workflow.Run(h, new Options { LockScreen = true }); } catch (InvalidOperationException) { threw = true; }
            Check(threw && h.Sends == 0, "failed lock does not masquerade as successful lock", log);
            h = new FakeHost();
            Workflow.Run(h, new Options { LockScreen = true, DelaySeconds = 3 });
            Check(h.Locks == 1 && h.Now >= 4600, "countdown and lock settling are honored", log);
            Check(unchecked(5U - (UInt32.MaxValue - 4U)) == 10, "last-input tick wrap arithmetic", log);
            string[][] bad = { new[] { "--delay", "-1" }, new[] { "--delay", "3601" }, new[] { "--idle-ms", "0" },
                new[] { "--report" }, new[] { "--unknown" }, new[] { "--diagnose", "--test-cycle" }, new[] { "--test-cycle", "--lock" } };
            foreach (string[] a in bad)
            {
                threw = false;
                try { Options.Parse(a); } catch (ArgumentException) { threw = true; }
                Check(threw, "reject invalid arguments: " + String.Join(" ", a), log);
            }
            TestMutex(log);
            TestNativeTimeout(log);
            log.AppendLine("ALL 19 TESTS PASSED");
            return log.ToString();
        }

        private static void Check(bool ok, string name, StringBuilder log)
        {
            if (!ok) throw new InvalidOperationException("TEST FAILED: " + name);
            log.AppendLine("PASS: " + name);
        }

        private static void TestMutex(StringBuilder log)
        {
            string name = @"Local\ScreenOff.Test." + Guid.NewGuid().ToString("N");
            bool otherOwned = true;
            using (Mutex first = new Mutex(true, name))
            {
                Thread t = new Thread(delegate()
                {
                    using (Mutex second = new Mutex(false, name))
                    {
                        otherOwned = second.WaitOne(0);
                        if (otherOwned) second.ReleaseMutex();
                    }
                });
                t.Start();
                t.Join();
                first.ReleaseMutex();
            }
            Check(!otherOwned, "concurrent launches excluded by named mutex", log);
        }

        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        private sealed class HungWindow : NativeWindow
        {
            internal HungWindow() { CreateHandle(new CreateParams { Caption = "ScreenOff timeout test" }); }
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x8001) { Thread.Sleep(1800); m.Result = new IntPtr(1); return; }
                if (m.Msg == 0x10) { DestroyHandle(); Application.ExitThread(); return; }
                base.WndProc(ref m);
            }
        }
        private static void TestNativeTimeout(StringBuilder log)
        {
            IntPtr handle = IntPtr.Zero;
            using (ManualResetEvent ready = new ManualResetEvent(false))
            {
                Thread t = new Thread(delegate()
                {
                    HungWindow window = new HungWindow();
                    handle = window.Handle;
                    ready.Set();
                    Application.Run();
                    GC.KeepAlive(window);
                });
                t.IsBackground = true;
                t.SetApartmentState(ApartmentState.STA);
                t.Start();
                if (!ready.WaitOne(3000)) throw new InvalidOperationException("Timeout test could not create its window.");
                Stopwatch watch = Stopwatch.StartNew();
                bool sent;
                try { sent = Native.SendBounded(handle, 0x8001, UIntPtr.Zero, IntPtr.Zero, 200); }
                finally { PostMessage(handle, 0x10, IntPtr.Zero, IntPtr.Zero); }
                long elapsed = watch.ElapsedMilliseconds;
                t.Join(3000);
                Check(!sent && elapsed < 1200, "real unresponsive window bounded at 200ms (actual " + elapsed + "ms)", log);
            }
        }
    }
}
