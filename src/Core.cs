using System;

namespace ScreenOff
{
    internal interface IHost
    {
        long Milliseconds { get; }
        uint InputStamp { get; }
        uint IdleMilliseconds { get; }
        bool ButtonsReleased { get; }
        bool DisplayOff { get; }
        void Wait(int milliseconds);
        bool Lock();
        bool SendOff(bool fallback);
    }

    internal sealed class Options
    {
        public int DelaySeconds;
        public int IdleMs = 800;
        public bool LockScreen;
        public bool Help;
        public bool Settings;
        public bool SelfTest;
        public bool TestCycle;
        public bool Diagnose;
        public string Report;

        public static Options Parse(string[] args)
        {
            Options o = new Options();
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "--delay": o.DelaySeconds = Number(args, ref i, 0, 3600); break;
                    case "--idle-ms": o.IdleMs = Number(args, ref i, 200, 5000); break;
                    case "--lock": o.LockScreen = true; break;
                    case "--help": case "-h": case "/?": o.Help = true; break;
                    case "--settings": o.Settings = true; break;
                    case "--self-test": o.SelfTest = true; break;
                    case "--test-cycle": o.TestCycle = true; break;
                    case "--diagnose": o.Diagnose = true; break;
                    case "--report":
                        if (++i == args.Length || String.IsNullOrWhiteSpace(args[i]))
                            throw new ArgumentException("--report requires a file path.");
                        o.Report = args[i]; break;
                    default: throw new ArgumentException("Unknown option: " + args[i]);
                }
            }
            int modes = (o.Help ? 1 : 0) + (o.Settings ? 1 : 0) + (o.SelfTest ? 1 : 0)
                + (o.TestCycle ? 1 : 0) + (o.Diagnose ? 1 : 0);
            if (modes > 1) throw new ArgumentException("Choose only one application mode.");
            if (modes > 0 && o.LockScreen) throw new ArgumentException("--lock is only valid in normal mode.");
            return o;
        }

        private static int Number(string[] args, ref int i, int min, int max)
        {
            int n;
            if (++i == args.Length || !Int32.TryParse(args[i], out n) || n < min || n > max)
                throw new ArgumentException("Numeric option must be between " + min + " and " + max + ".");
            return n;
        }
    }

    internal static class Workflow
    {
        // Return values describe the evidence, not a guarantee about physical backlights.
        public static string Run(IHost h, Options o)
        {
            long delayEnd = h.Milliseconds + o.DelaySeconds * 1000L;
            while (h.Milliseconds < delayEnd) h.Wait(50);
            long start = h.Milliseconds;
            while (h.Milliseconds - start < o.IdleMs || h.IdleMilliseconds < o.IdleMs || !h.ButtonsReleased)
            {
                if (h.Milliseconds - start >= 10000) return "cancelled-input-active";
                h.Wait(25);
            }
            if (o.LockScreen)
            {
                if (!h.Lock()) throw new InvalidOperationException("Windows refused to lock the workstation.");
                h.Wait(800);
            }
            uint input = h.InputStamp;
            bool sent = h.SendOff(false);
            string observed = Observe(h, input);
            if (observed != null) return observed;
            // A deliberate wake must never be followed by another power-off command.
            if (h.InputStamp != input) return "user-input-after-request";
            sent = h.SendOff(true) || sent;
            observed = Observe(h, input);
            if (observed != null) return observed;
            if (!sent) throw new InvalidOperationException("Both bounded monitor-off requests failed or timed out.");
            return "request-sent-unconfirmed";
        }

        private static string Observe(IHost h, uint input)
        {
            long end = h.Milliseconds + 1300;
            while (h.Milliseconds < end)
            {
                if (h.DisplayOff) return "display-off-confirmed";
                if (h.InputStamp != input) return "user-input-after-request";
                h.Wait(25);
            }
            return null;
        }
    }
}
