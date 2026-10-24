using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace ScreenOff
{
    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct LastInput { public uint Size; public uint Time; }
        [DllImport("user32.dll", SetLastError = true)] internal static extern bool GetLastInputInfo(ref LastInput info);
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] internal static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] internal static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll", SetLastError = true)] internal static extern bool LockWorkStation();
        [DllImport("kernel32.dll")] internal static extern void SetLastError(uint error);
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        internal static extern IntPtr SendMessageTimeout(IntPtr window, uint message, UIntPtr wParam,
            IntPtr lParam, uint flags, uint timeout, out UIntPtr result);
        [DllImport("user32.dll", SetLastError = true)]
        internal static extern IntPtr RegisterPowerSettingNotification(IntPtr recipient, ref Guid setting, uint flags);
        [DllImport("user32.dll")] internal static extern bool UnregisterPowerSettingNotification(IntPtr handle);
        [DllImport("user32.dll")] internal static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);

        internal static bool SendBounded(IntPtr window, uint message, UIntPtr wParam, IntPtr lParam, uint timeout)
        {
            if (window == IntPtr.Zero) return false;
            UIntPtr ignored;
            SetLastError(0);
            return SendMessageTimeout(window, message, wParam, lParam, 0x23, timeout, out ignored) != IntPtr.Zero;
        }
        internal static void Wake()
        {
            // Small, reversible synthetic movement, used only in the explicit hardware test.
            mouse_event(1, 1, 0, 0, UIntPtr.Zero);
            mouse_event(1, unchecked((uint)-1), 0, 0, UIntPtr.Zero);
        }
    }

    internal sealed class PowerObserver : NativeWindow, IDisposable
    {
        private static readonly Guid DisplayGuid = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
        private IntPtr registration;
        public int State = -1;
        public bool SawOff;
        public bool SawOnAfterOff;
        public bool Registered { get { return registration != IntPtr.Zero; } }
        public readonly List<string> Events = new List<string>();
        public PowerObserver()
        {
            CreateHandle(new CreateParams { Caption = "ScreenOff power observer", Style = 0 });
            Guid guid = DisplayGuid;
            registration = Native.RegisterPowerSettingNotification(Handle, ref guid, 0);
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x218 && m.WParam.ToInt64() == 0x8013 && m.LParam != IntPtr.Zero)
            {
                Guid guid = (Guid)Marshal.PtrToStructure(m.LParam, typeof(Guid));
                if (guid == DisplayGuid && Marshal.ReadInt32(m.LParam, 16) == 4)
                {
                    State = Marshal.ReadInt32(m.LParam, 20);
                    Events.Add(DateTime.UtcNow.ToString("o") + " display=" + State);
                    if (State == 0) SawOff = true;
                    if (State == 1 && SawOff) SawOnAfterOff = true;
                }
                m.Result = new IntPtr(1);
                return;
            }
            base.WndProc(ref m);
        }
        public void Dispose()
        {
            if (registration != IntPtr.Zero) Native.UnregisterPowerSettingNotification(registration);
            DestroyHandle();
        }
    }

    internal sealed class WindowsHost : IHost
    {
        private readonly Stopwatch clock = Stopwatch.StartNew();
        internal readonly PowerObserver Observer;
        internal readonly List<string> Requests = new List<string>();
        internal WindowsHost(PowerObserver observer) { Observer = observer; }
        public long Milliseconds { get { return clock.ElapsedMilliseconds; } }
        public uint InputStamp
        {
            get
            {
                Native.LastInput info = new Native.LastInput { Size = 8 };
                if (!Native.GetLastInputInfo(ref info)) throw new Win32Exception(Marshal.GetLastWin32Error());
                return info.Time;
            }
        }
        public uint IdleMilliseconds { get { return unchecked((uint)Environment.TickCount - InputStamp); } }
        public bool ButtonsReleased
        {
            get
            {
                int[] keys = { 1, 2, 4, 5, 6, 13, 32, 16, 17, 18, 91, 92 };
                foreach (int key in keys) if ((Native.GetAsyncKeyState(key) & 0x8000) != 0) return false;
                return true;
            }
        }
        public bool DisplayOff { get { return Observer.State == 0; } }
        public void Wait(int milliseconds) { Application.DoEvents(); Thread.Sleep(milliseconds); Application.DoEvents(); }
        public bool Lock() { return Native.LockWorkStation(); }
        public bool SendOff(bool fallback)
        {
            IntPtr window = fallback ? Native.GetDesktopWindow() : Native.GetShellWindow();
            if (window == IntPtr.Zero) window = Native.GetDesktopWindow();
            bool ok = Native.SendBounded(window, 0x112, new UIntPtr(0xF170), new IntPtr(2), 1500);
            Requests.Add((fallback ? "desktop" : "shell") + ": " + (ok ? "accepted" : "failed/timeout")
                + ", win32=" + Marshal.GetLastWin32Error());
            Application.DoEvents();
            return ok;
        }
    }
}
