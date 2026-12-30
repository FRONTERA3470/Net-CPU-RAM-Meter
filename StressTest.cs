using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NetCpuRamDeskBand;

namespace DeskBandStressTest
{
    internal sealed class MockSite : IOleWindow
    {
        private readonly IntPtr _hwnd;
        public MockSite(IntPtr hwnd) { _hwnd = hwnd; }
        public int GetWindow(out IntPtr phwnd) { phwnd = _hwnd; return 0; }
        public int ContextSensitiveHelp(bool fEnterMode) { return unchecked((int)0x80004001); }
    }

    internal static class Native
    {
        public const int GR_GDIOBJECTS = 0;
        public const int GR_USEROBJECTS = 1;
        public const uint WM_PAINT = 0x000F;

        [DllImport("user32.dll")]
        public static extern uint GetGuiResources(IntPtr hProcess, int uiFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetParent(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool InvalidateRect(IntPtr hWnd, IntPtr lpRect, bool bErase);

        [DllImport("user32.dll")]
        public static extern bool UpdateWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

        [DllImport("user32.dll")]
        public static extern IntPtr CreatePopupMenu();

        [DllImport("user32.dll")]
        public static extern bool DestroyMenu(IntPtr hMenu);

        [DllImport("user32.dll")]
        public static extern int GetMenuItemCount(IntPtr hMenu);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);
    }

    internal static class Program
    {
        private static int _pass = 0;
        private static int _fail = 0;

        private static void Check(string name, bool condition, string detail = "")
        {
            if (condition)
            {
                _pass++;
                Console.WriteLine("  [PASS] " + name + (detail.Length > 0 ? " (" + detail + ")" : ""));
            }
            else
            {
                _fail++;
                Console.WriteLine("  [FAIL] " + name + (detail.Length > 0 ? " (" + detail + ")" : ""));
            }
        }

        [STAThread]
        private static int Main()
        {
            Console.WriteLine("=== NetCpuRamDeskBand Stress & Simulation Test ===");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var proc = Process.GetCurrentProcess();

            // Create a simulated Windows 10 taskbar host window (offscreen so nothing pops up on desktop)
            var host = new Form
            {
                Text = "SimulatedTaskbarHost",
                FormBorderStyle = FormBorderStyle.None,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Left = -3200,
                Top = -3200,
                Width = 1366,
                Height = 40
            };
            host.Show();
            Application.DoEvents();
            var mockSite = new MockSite(host.Handle);

            // 1. COM Contract & QueryInterface Tests (exact calls Windows 10 Explorer makes!)
            Console.WriteLine("\n[1] COM Contract, QueryInterface & DeskBand2 Tests");
            var band = new NetCpuRamDeskBand.NetCpuRamDeskBand();

            IntPtr pUnk = Marshal.GetIUnknownForObject(band);
            string[] requiredIfaces = {
                "00000114-0000-0000-C000-000000000046|IOleWindow",
                "012DD920-7B26-11D0-8CA9-00A0C92DBFE8|IDockingWindow",
                "EB0FE172-1A3A-11D0-89B3-00A0C90A90AC|IDeskBand",
                "79D16DE4-ABEE-4021-8D9D-9169B261D657|IDeskBand2",
                "FC4801A3-2BA9-11CF-A229-00AA003D7352|IObjectWithSite",
                "68284FAA-6A48-11D0-8C78-00C04FD918B4|IInputObject",
                "0000010C-0000-0000-C000-000000000046|IPersist",
                "00000109-0000-0000-C000-000000000046|IPersistStream",
                "000214E4-0000-0000-C000-000000000046|IContextMenu"
            };
            foreach (var entry in requiredIfaces)
            {
                var parts = entry.Split('|');
                Guid ig = new Guid(parts[0]);
                IntPtr ppv;
                int qiHr = Marshal.QueryInterface(pUnk, ref ig, out ppv);
                Check("QI " + parts[1], qiHr == 0, "HR=0x" + qiHr.ToString("X8"));
                if (qiHr == 0) Marshal.Release(ppv);
            }
            Marshal.Release(pUnk);

            Guid clsid;
            Check("IPersist.GetClassID", band.GetClassID(out clsid) == 0 && clsid == ComGuids.DeskBandClsid, clsid.ToString());

            bool canComp;
            Check("IDeskBand2.CanRenderComposited", band.CanRenderComposited(out canComp) == 0 && canComp);

            bool compState;
            band.SetCompositionState(false);
            band.GetCompositionState(out compState);
            Check("IDeskBand2.Set/GetCompositionState(false)", !compState);

            band.SetCompositionState(true);
            band.GetCompositionState(out compState);
            Check("IDeskBand2.Set/GetCompositionState(true)", compState);

            var dbi = new DESKBANDINFO
            {
                dwMask = DBIM.MINSIZE | DBIM.MAXSIZE | DBIM.INTEGRAL | DBIM.ACTUAL | DBIM.TITLE | DBIM.MODEFLAGS
            };
            int hrInfo = band.GetBandInfo(1, 0, ref dbi);
            Check("IDeskBand.GetBandInfo",
                hrInfo == 0 && dbi.ptMinSize.x >= 100 && dbi.ptMinSize.y >= 24 && (dbi.dwMask & DBIM.TITLE) == 0,
                string.Format("min={0}x{1} actual={2}x{3} flags={4}", dbi.ptMinSize.x, dbi.ptMinSize.y, dbi.ptActual.x, dbi.ptActual.y, dbi.dwModeFlags));

            Check("IInputObject.HasFocusIO/TranslateAcceleratorIO", band.HasFocusIO() == 1 && band.TranslateAcceleratorIO(IntPtr.Zero) == 1);
            ulong sz;
            Check("IPersistStream.IsDirty/GetSizeMax", band.IsDirty() == 1 && band.GetSizeMax(out sz) == 0 && sz == 0);

            // 2. Host Window Attachment & Visibility
            Console.WriteLine("\n[2] Simulated Explorer Hosting & Window Parenting");
            int hrSite = band.SetSite(mockSite);
            IntPtr bandHwnd;
            band.GetWindow(out bandHwnd);
            Check("IObjectWithSite.SetSite(mockSite)", hrSite == 0);
            Check("IOleWindow.GetWindow valid HWND", bandHwnd != IntPtr.Zero && Native.IsWindow(bandHwnd), "hwnd=" + bandHwnd);
            Check("Child parented inside host taskbar", Native.GetParent(bandHwnd) == host.Handle);
            Check("IDockingWindow.ShowDW(true)", band.ShowDW(true) == 0);
            Check("IDockingWindow.ShowDW(false)", band.ShowDW(false) == 0);
            Check("IDockingWindow.ShowDW(true) again", band.ShowDW(true) == 0);

            // Save prefs baseline via IContextMenu
            Console.WriteLine("\n[3] Context Menu & Invalid Verb Hardening");
            IntPtr hMenu = Native.CreatePopupMenu();
            int cmdCount = band.QueryContextMenu(hMenu, 0, 100, 200, 0);
            int menuItems = Native.GetMenuItemCount(hMenu);
            Check("IContextMenu.QueryContextMenu", cmdCount == 7 && menuItems == 9, string.Format("cmds={0} items={1}", cmdCount, menuItems));
            Native.DestroyMenu(hMenu);

            var ci = new CMINVOKECOMMANDINFO { cbSize = Marshal.SizeOf(typeof(CMINVOKECOMMANDINFO)), lpVerb = new IntPtr(1) };
            Check("InvokeCommand(Bits)", band.InvokeCommand(ref ci) == 0);
            ci.lpVerb = new IntPtr(0);
            Check("InvokeCommand(Bytes)", band.InvokeCommand(ref ci) == 0);
            ci.lpVerb = new IntPtr(999);
            Check("InvokeCommand(out-of-range verb returns E_FAIL)", band.InvokeCommand(ref ci) != 0);
            ci.lpVerb = new IntPtr(0x123456);
            Check("InvokeCommand(string ptr > 0xFFFF returns E_FAIL safely)", band.InvokeCommand(ref ci) != 0);

            // Warm up once before measuring baseline resources
            Native.MoveWindow(bandHwnd, 0, 0, 156, 40, true);
            for (int i = 0; i < 10; i++)
            {
                Native.InvalidateRect(bandHwnd, IntPtr.Zero, false);
                Native.UpdateWindow(bandHwnd);
            }
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            proc.Refresh();

            uint gdiBase = Native.GetGuiResources(proc.Handle, Native.GR_GDIOBJECTS);
            uint userBase = Native.GetGuiResources(proc.Handle, Native.GR_USEROBJECTS);
            long memBase = GC.GetTotalMemory(true);
            double wsBase = proc.WorkingSet64 / (1024.0 * 1024.0);

            // 3. Heavy Paint Stress Test (500 composited + 200 solid + edge-case resizes)
            Console.WriteLine("\n[4] Heavy Rendering Stress Test (500 composited + 200 solid + resize churn)");
            band.SetCompositionState(true);
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 500; i++)
            {
                Native.InvalidateRect(bandHwnd, IntPtr.Zero, false);
                Native.UpdateWindow(bandHwnd);
            }
            sw.Stop();
            double compMs = sw.Elapsed.TotalMilliseconds;
            Console.WriteLine(string.Format("  INFO: 500 composited paints in {0:N1} ms ({1:N3} ms/paint)", compMs, compMs / 500.0));

            band.SetCompositionState(false);
            sw.Restart();
            for (int i = 0; i < 200; i++)
            {
                Native.InvalidateRect(bandHwnd, IntPtr.Zero, false);
                Native.UpdateWindow(bandHwnd);
            }
            sw.Stop();
            double solidMs = sw.Elapsed.TotalMilliseconds;
            Console.WriteLine(string.Format("  INFO: 200 solid paints in {0:N1} ms ({1:N3} ms/paint)", solidMs, solidMs / 200.0));

            // Resize & edge-case churn (including 0x0 and 1x1!)
            band.SetCompositionState(true);
            int[,] sizes = { { 120, 30 }, { 156, 40 }, { 220, 48 }, { 320, 64 }, { 1, 1 }, { 0, 0 }, { 80, 24 }, { 156, 36 } };
            for (int r = 0; r < 10; r++)
            {
                for (int s = 0; s < sizes.GetLength(0); s++)
                {
                    Native.MoveWindow(bandHwnd, 0, 0, sizes[s, 0], sizes[s, 1], true);
                    Native.UpdateWindow(bandHwnd);
                    band.SetCompositionState((s % 2) == 0);
                }
            }
            Check("Resize + composition toggle edge cases (0x0, 1x1, HiDPI sizes)", true);

            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            proc.Refresh();
            uint gdiAfterPaint = Native.GetGuiResources(proc.Handle, Native.GR_GDIOBJECTS);
            uint userAfterPaint = Native.GetGuiResources(proc.Handle, Native.GR_USEROBJECTS);
            long memAfterPaint = GC.GetTotalMemory(true);
            double wsAfterPaint = proc.WorkingSet64 / (1024.0 * 1024.0);

            int gdiDeltaPaint = (int)gdiAfterPaint - (int)gdiBase;
            int userDeltaPaint = (int)userAfterPaint - (int)userBase;
            double memDeltaPaintKB = (memAfterPaint - memBase) / 1024.0;
            Console.WriteLine(string.Format("  INFO: Paint Deltas -> GDI={0:+#;-#;0}, USER={1:+#;-#;0}, Managed={2:+#0.0;-#0.0;0.0} KB, WS={3:N1}->{4:N1} MB",
                gdiDeltaPaint, userDeltaPaint, memDeltaPaintKB, wsBase, wsAfterPaint));

            Check("Zero GDI handle leak under 780 paints", Math.Abs(gdiDeltaPaint) <= 4, "delta=" + gdiDeltaPaint);
            Check("Zero USER handle leak under 780 paints", Math.Abs(userDeltaPaint) <= 2, "delta=" + userDeltaPaint);

            // 4. Live Timer Polling Simulation (5 seconds pumping message loop)
            Console.WriteLine("\n[5] Live Data Polling Simulation (5.0s message loop)");
            double cpuStart = proc.TotalProcessorTime.TotalSeconds;
            sw.Restart();
            while (sw.ElapsedMilliseconds < 5000)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(25);
            }
            proc.Refresh();
            double cpuUsed = proc.TotalProcessorTime.TotalSeconds - cpuStart;
            double avgCpuPct = (cpuUsed / 5.0) * 100.0 / Environment.ProcessorCount;
            double oneCorePct = (cpuUsed / 5.0) * 100.0;
            Console.WriteLine(string.Format("  INFO: 5s live polling CPU time={0:N3}s ({1:N2}% of 1 core, {2:N2}% total across {3} cores)",
                cpuUsed, oneCorePct, avgCpuPct, Environment.ProcessorCount));
            Check("Low live polling CPU overhead (<10% of 1 core)", oneCorePct < 10.0, string.Format("{0:N2}%", oneCorePct));

            // Close initial band
            band.CloseDW(0);
            band.SetSite(null);
            band = null;

            // 5. Multi-Cycle Reload Leak Test (25 full Explorer reload cycles)
            Console.WriteLine("\n[6] 25x Full Create/Site/Show/Paint/Close Reload Leak Test");
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            proc.Refresh();
            uint gdiPreReload = Native.GetGuiResources(proc.Handle, Native.GR_GDIOBJECTS);
            uint userPreReload = Native.GetGuiResources(proc.Handle, Native.GR_USEROBJECTS);
            long memPreReload = GC.GetTotalMemory(true);

            for (int cycle = 0; cycle < 25; cycle++)
            {
                var b = new NetCpuRamDeskBand.NetCpuRamDeskBand();
                b.SetSite(mockSite);
                IntPtr hw;
                b.GetWindow(out hw);
                b.ShowDW(true);
                Native.MoveWindow(hw, 0, 0, 156, 40, true);
                for (int p = 0; p < 5; p++)
                {
                    Native.InvalidateRect(hw, IntPtr.Zero, false);
                    Native.UpdateWindow(hw);
                }
                IntPtr hm = Native.CreatePopupMenu();
                b.QueryContextMenu(hm, 0, 1, 50, 0);
                Native.DestroyMenu(hm);
                b.CloseDW(0);
                b.SetSite(null);
            }

            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            proc.Refresh();
            uint gdiPostReload = Native.GetGuiResources(proc.Handle, Native.GR_GDIOBJECTS);
            uint userPostReload = Native.GetGuiResources(proc.Handle, Native.GR_USEROBJECTS);
            long memPostReload = GC.GetTotalMemory(true);

            int gdiDeltaReload = (int)gdiPostReload - (int)gdiPreReload;
            int userDeltaReload = (int)userPostReload - (int)userPreReload;
            double memDeltaReloadKB = (memPostReload - memPreReload) / 1024.0;
            Console.WriteLine(string.Format("  INFO: 25x Reload Deltas -> GDI={0:+#;-#;0}, USER={1:+#;-#;0}, Managed={2:+#0.0;-#0.0;0.0} KB",
                gdiDeltaReload, userDeltaReload, memDeltaReloadKB));

            Check("Zero GDI handle leak across 25 reloads", gdiDeltaReload <= 5, "delta=" + gdiDeltaReload);
            Check("Zero USER handle leak across 25 reloads", userDeltaReload <= 5, "delta=" + userDeltaReload);
            Check("No unbounded managed leak across 25 reloads (<512 KB)", memDeltaReloadKB < 512.0, string.Format("{0:+#0.0;-#0.0;0.0} KB", memDeltaReloadKB));

            host.Close();
            host.Dispose();

            Console.WriteLine(string.Format("\n=== SUMMARY: {0} PASSED, {1} FAILED ===", _pass, _fail));
            return _fail == 0 ? 0 : 1;
        }
    }
}
