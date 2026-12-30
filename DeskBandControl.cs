using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NetCpuRamDeskBand
{
    public sealed class DeskBandControl : UserControl
    {
        private const string PrefsKey = @"Software\NetCpuRamDeskBand";
        private const int SRCCOPY = 0x00CC0020;

        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME { public uint dwLowDateTime, dwHighDateTime; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFOHEADER
        {
            public int biSize;
            public int biWidth;
            public int biHeight;
            public short biPlanes;
            public short biBitCount;
            public int biCompression;
            public int biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public int biClrUsed;
            public int biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFO
        {
            public BITMAPINFOHEADER bmiHeader;
            public uint bmiColors;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MIB_IF_ROW2
        {
            public ulong InterfaceLuid;
            public uint InterfaceIndex;
            public Guid InterfaceGuid;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 257)]
            public string Alias;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 257)]
            public string Description;
            public uint PhysicalAddressLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] PhysicalAddress;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] PermanentPhysicalAddress;
            public uint Mtu;
            public uint Type;
            public uint TunnelType;
            public uint MediaType;
            public uint PhysicalMediumType;
            public uint AccessType;
            public uint DirectionType;
            public byte InterfaceAndOperStatusFlags;
            public uint OperStatus; // 1 = Up
            public uint AdminStatus;
            public uint MediaConnectState;
            public Guid NetworkGuid;
            public uint ConnectionType;
            public ulong TransmitLinkSpeed;
            public ulong ReceiveLinkSpeed;
            public ulong InOctets;
            public ulong InUcastPkts;
            public ulong InNUcastPkts;
            public ulong InDiscards;
            public ulong InErrors;
            public ulong InUnknownProtos;
            public ulong InUcastOctets;
            public ulong InMulticastOctets;
            public ulong InBroadcastOctets;
            public ulong OutOctets;
            public ulong OutUcastPkts;
            public ulong OutNUcastPkts;
            public ulong OutDiscards;
            public ulong OutErrors;
            public ulong OutUcastOctets;
            public ulong OutMulticastOctets;
            public ulong OutBroadcastOctets;
            public ulong OutQLen;
        }

        [DllImport("iphlpapi.dll")]
        private static extern uint GetIfEntry2(ref MIB_IF_ROW2 Row);

        [DllImport("kernel32.dll")]
        private static extern bool GetSystemTimes(out FILETIME idleTime, out FILETIME kernelTime, out FILETIME userTime);

        [DllImport("kernel32.dll")]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX memStatus);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint usage, out IntPtr ppvBits, IntPtr hSection, uint offset);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight, IntPtr hdcSrc, int nXSrc, int nYSrc, int dwRop);

        private sealed class TrackedAdapter
        {
            public uint IfIndex;
            public string Name;
            public ulong PrevRx;
            public ulong PrevTx;
            public bool HasSample;
        }

        private readonly Timer _timer;
        private readonly ToolTip _tooltip;
        private readonly List<TrackedAdapter> _adapters = new List<TrackedAdapter>();
        private long _lastAdapterRefreshTick;

        private long _lastTickMs;
        private ulong _prevIdle, _prevKernel, _prevUser;
        private bool _hasCpuSample;

        private double _downBps, _upBps;
        private long _sessionDown, _sessionUp;
        private int _cpuPct, _ramPct;
        private double _ramUsedGb, _ramTotalGb;
        private string _activeAdapter = "—";
        private string _lastKey = string.Empty;

        private bool _composited = true;
        private bool _darkTaskbar = true;
        private bool _useBits;
        private int _intervalMs = 1000;

        // Cached drawing resources (rebuilt only when DPI/size/theme changes)
        private float _cachedScale = -1f;
        private Font _textFont;
        private Font _labelFont;
        private readonly StringFormat _rightFmt = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        private readonly StringFormat _leftFmt = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };

        private Bitmap _backBmp;
        private byte[] _pixelBuf;
        private int _bufW, _bufH;

        public bool UseBits { get { return _useBits; } }
        public int IntervalMs { get { return _intervalMs; } }

        public DeskBandControl()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Margin = Padding.Empty;
            Padding = Padding.Empty;
            Width = 156;
            Height = 36;
            Cursor = Cursors.Default;

            LoadPrefs();
            DetectTheme();
            EnsureFonts(1f);

            _tooltip = new ToolTip { InitialDelay = 250, AutoPopDelay = 12000 };
            MouseEnter += OnBandMouseEnter;
            DoubleClick += OnBandDoubleClick;

            _lastTickMs = Environment.TickCount;
            RefreshAdapterList();
            SampleAll();

            _timer = new Timer { Interval = _intervalMs };
            _timer.Tick += delegate { SampleAll(); };
            _timer.Start();

            try { SystemEvents.UserPreferenceChanged += OnUserPrefChanged; } catch { }
        }

        public void SetCompositionState(bool enabled)
        {
            if (_composited == enabled) return;
            _composited = enabled;
            _lastKey = string.Empty;
            Invalidate();
        }

        public void SetUnitsBits(bool useBits)
        {
            _useBits = useBits;
            SavePrefs();
            _lastKey = string.Empty;
            Invalidate();
        }

        public void SetIntervalMs(int ms)
        {
            _intervalMs = (ms == 2000 || ms == 3000) ? ms : 1000;
            _timer.Interval = _intervalMs;
            SavePrefs();
        }

        public void ResetSessionTotals()
        {
            _sessionDown = 0;
            _sessionUp = 0;
        }

        public int GetDesiredWidthPx()
        {
            double scale = GetDpiScale();
            return (int)Math.Ceiling(156.0 * scale);
        }

        public int GetDesiredHeightPx()
        {
            double scale = GetDpiScale();
            return (int)Math.Ceiling(36.0 * scale);
        }

        private double GetDpiScale()
        {
            try
            {
                if (IsHandleCreated)
                {
                    uint dpi = GetDpiForWindow(Handle);
                    if (dpi > 0) return dpi / 96.0;
                }
            }
            catch { }
            return 1.0;
        }

        private void EnsureFonts(float scale)
        {
            if (Math.Abs(_cachedScale - scale) < 0.01f && _textFont != null && _labelFont != null)
                return;
            _cachedScale = scale;
            if (_textFont != null) _textFont.Dispose();
            if (_labelFont != null) _labelFont.Dispose();
            _textFont = new Font("Segoe UI", 8.2f * scale, FontStyle.Regular, GraphicsUnit.Point);
            _labelFont = new Font("Segoe UI", 7.4f * scale, FontStyle.Bold, GraphicsUnit.Point);
        }

        private void OnBandMouseEnter(object sender, EventArgs e)
        {
            try
            {
                _tooltip.SetToolTip(this,
                    string.Format("Network ({0})\n↑ Upload: {1}  (Total: {2})\n↓ Download: {3}  (Total: {4})\n\nCPU: {5}%\nRAM: {6:0.0} / {7:0.0} GB ({8}%)\n\nDouble-click for Task Manager · Right-click for options",
                        _activeAdapter,
                        FormatSpeed(_upBps), FormatBytes(_sessionUp),
                        FormatSpeed(_downBps), FormatBytes(_sessionDown),
                        _cpuPct, _ramUsedGb, _ramTotalGb, _ramPct));
            }
            catch { }
        }

        private void OnBandDoubleClick(object sender, EventArgs e)
        {
            try { Process.Start("taskmgr.exe"); } catch { }
        }

        private void OnUserPrefChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            DetectTheme();
            _lastKey = string.Empty;
            if (IsHandleCreated) Invalidate();
        }

        private void DetectTheme()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    object val = key != null ? key.GetValue("SystemUsesLightTheme") : null;
                    if (val is int) _darkTaskbar = ((int)val == 0);
                }
            }
            catch { _darkTaskbar = true; }
        }

        private void LoadPrefs()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(PrefsKey, false))
                {
                    if (key == null) return;
                    object bits = key.GetValue("UseBits");
                    if (bits is int) _useBits = ((int)bits != 0);
                    object iv = key.GetValue("IntervalMs");
                    if (iv is int)
                    {
                        int ms = (int)iv;
                        if (ms == 1000 || ms == 2000 || ms == 3000) _intervalMs = ms;
                    }
                }
            }
            catch { }
        }

        private void SavePrefs()
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(PrefsKey))
                {
                    if (key == null) return;
                    key.SetValue("UseBits", _useBits ? 1 : 0, RegistryValueKind.DWord);
                    key.SetValue("IntervalMs", _intervalMs, RegistryValueKind.DWord);
                }
            }
            catch { }
        }

        private void RefreshAdapterList()
        {
            _lastAdapterRefreshTick = Environment.TickCount;
            var keep = new Dictionary<uint, TrackedAdapter>();
            for (int i = 0; i < _adapters.Count; i++)
                keep[_adapters[i].IfIndex] = _adapters[i];

            _adapters.Clear();
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                        continue;

                    string desc = ni.Description.ToLowerInvariant();
                    if (desc.Contains("virtual") || desc.Contains("hyper-v") || desc.Contains("vmware"))
                        continue;

                    var props = ni.GetIPProperties();
                    var ipv4 = props != null ? props.GetIPv4Properties() : null;
                    if (ipv4 == null || ipv4.Index <= 0) continue;

                    uint idx = (uint)ipv4.Index;
                    TrackedAdapter existing;
                    if (keep.TryGetValue(idx, out existing))
                    {
                        existing.Name = ni.Name;
                        _adapters.Add(existing);
                    }
                    else
                    {
                        _adapters.Add(new TrackedAdapter { IfIndex = idx, Name = ni.Name });
                    }
                }
            }
            catch { }
        }

        private void SampleAll()
        {
            try
            {
                SampleCpu();
                SampleRam();
                SampleNetworkFast();

                string key = string.Format("{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                    FormatSpeed(_upBps), FormatSpeed(_downBps), _cpuPct, _ramPct, _useBits, _darkTaskbar, _composited);

                if (key != _lastKey)
                {
                    _lastKey = key;
                    Invalidate();
                }
            }
            catch { }
        }

        private void SampleCpu()
        {
            FILETIME idleFt, kernelFt, userFt;
            if (!GetSystemTimes(out idleFt, out kernelFt, out userFt)) return;
            ulong idle = ((ulong)idleFt.dwHighDateTime << 32) | idleFt.dwLowDateTime;
            ulong kernel = ((ulong)kernelFt.dwHighDateTime << 32) | kernelFt.dwLowDateTime;
            ulong user = ((ulong)userFt.dwHighDateTime << 32) | userFt.dwLowDateTime;

            if (_hasCpuSample)
            {
                ulong dIdle = idle - _prevIdle;
                ulong total = (kernel - _prevKernel) + (user - _prevUser);
                if (total > 0)
                {
                    double busy = (double)(total - dIdle) / total * 100.0;
                    _cpuPct = (int)Math.Round(Math.Max(0, Math.Min(100, busy)));
                }
            }
            _prevIdle = idle; _prevKernel = kernel; _prevUser = user;
            _hasCpuSample = true;
        }

        private void SampleRam()
        {
            var mem = new MEMORYSTATUSEX();
            mem.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            if (GlobalMemoryStatusEx(ref mem))
            {
                _ramPct = (int)mem.dwMemoryLoad;
                _ramTotalGb = mem.ullTotalPhys / 1073741824.0;
                _ramUsedGb = (mem.ullTotalPhys - mem.ullAvailPhys) / 1073741824.0;
            }
        }

        private void SampleNetworkFast()
        {
            long now = Environment.TickCount;
            double dt = Math.Max(0.2, (now - _lastTickMs) / 1000.0);
            _lastTickMs = now;

            // Only re-enumerate network adapters every 15 seconds; hot path uses zero-alloc GetIfEntry2!
            if (_adapters.Count == 0 || unchecked(now - _lastAdapterRefreshTick) > 15000)
                RefreshAdapterList();

            double dRxTotal = 0, dTxTotal = 0;
            string bestName = "Disconnected";
            double bestScore = -1;

            for (int i = 0; i < _adapters.Count; i++)
            {
                var a = _adapters[i];
                var row = new MIB_IF_ROW2();
                row.InterfaceIndex = a.IfIndex;
                if (GetIfEntry2(ref row) != 0 || row.OperStatus != 1)
                    continue;

                ulong rx = row.InOctets;
                ulong tx = row.OutOctets;

                if (a.HasSample)
                {
                    double dRx = rx >= a.PrevRx ? (double)(rx - a.PrevRx) : 0;
                    double dTx = tx >= a.PrevTx ? (double)(tx - a.PrevTx) : 0;
                    dRxTotal += dRx;
                    dTxTotal += dTx;
                    if (dRx + dTx > bestScore) { bestScore = dRx + dTx; bestName = a.Name; }
                }
                else if (bestName == "Disconnected")
                {
                    bestName = a.Name;
                }

                a.PrevRx = rx;
                a.PrevTx = tx;
                a.HasSample = true;
            }

            _downBps = dRxTotal / dt;
            _upBps = dTxTotal / dt;
            if (_downBps > 5e9) _downBps = 0;
            if (_upBps > 5e9) _upBps = 0;
            _sessionDown += (long)dRxTotal;
            _sessionUp += (long)dTxTotal;
            _activeAdapter = bestName;
        }

        private void EnsureBackBuffer(int w, int h)
        {
            if (_backBmp != null && _bufW == w && _bufH == h) return;
            if (_backBmp != null) { _backBmp.Dispose(); _backBmp = null; }
            _bufW = w;
            _bufH = h;
            _backBmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            _pixelBuf = new byte[w * h * 4];
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Handled inside OnPaint for zero flicker
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            int w = Width;
            int h = Height;
            if (w <= 0 || h <= 0) return;

            try
            {
                EnsureBackBuffer(w, h);
                using (var g = Graphics.FromImage(_backBmp))
                {
                    if (_composited)
                        g.Clear(Color.FromArgb(0, 0, 0, 0));
                    else
                        g.Clear(_darkTaskbar ? Color.FromArgb(16, 16, 16) : Color.FromArgb(238, 238, 238));

                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    DrawContent(g, w, h);
                }

                if (_composited)
                    BlitComposited(e.Graphics, w, h);
                else
                    e.Graphics.DrawImageUnscaled(_backBmp, 0, 0);
            }
            catch { }
        }

        private void BlitComposited(Graphics target, int w, int h)
        {
            IntPtr hdcDest = target.GetHdc();
            IntPtr memDc = IntPtr.Zero;
            IntPtr hDib = IntPtr.Zero;
            IntPtr oldObj = IntPtr.Zero;
            try
            {
                var bmi = new BITMAPINFO();
                bmi.bmiHeader.biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER));
                bmi.bmiHeader.biWidth = w;
                bmi.bmiHeader.biHeight = -h;
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = 0;

                IntPtr bitsPtr;
                memDc = CreateCompatibleDC(hdcDest);
                hDib = CreateDIBSection(memDc, ref bmi, 0, out bitsPtr, IntPtr.Zero, 0);
                if (hDib != IntPtr.Zero && bitsPtr != IntPtr.Zero)
                {
                    var data = _backBmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                    try
                    {
                        int byteCount = Math.Abs(data.Stride) * h;
                        if (_pixelBuf == null || _pixelBuf.Length < byteCount)
                            _pixelBuf = new byte[byteCount];
                        Marshal.Copy(data.Scan0, _pixelBuf, 0, byteCount);
                        Marshal.Copy(_pixelBuf, 0, bitsPtr, byteCount);
                    }
                    finally
                    {
                        _backBmp.UnlockBits(data);
                    }

                    oldObj = SelectObject(memDc, hDib);
                    BitBlt(hdcDest, 0, 0, w, h, memDc, 0, 0, SRCCOPY);
                }
            }
            finally
            {
                if (oldObj != IntPtr.Zero && memDc != IntPtr.Zero) SelectObject(memDc, oldObj);
                if (hDib != IntPtr.Zero) DeleteObject(hDib);
                if (memDc != IntPtr.Zero) DeleteDC(memDc);
                target.ReleaseHdc(hdcDest);
            }
        }

        private void DrawContent(Graphics g, int w, int h)
        {
            float s = (float)GetDpiScale();
            EnsureFonts(s);

            Color fg = _darkTaskbar ? Color.FromArgb(255, 245, 245, 245) : Color.FromArgb(255, 24, 24, 24);
            Color muted = _darkTaskbar ? Color.FromArgb(220, 190, 190, 190) : Color.FromArgb(220, 80, 80, 80);
            Color divider = _darkTaskbar ? Color.FromArgb(80, 255, 255, 255) : Color.FromArgb(55, 0, 0, 0);
            Color upCol = _darkTaskbar ? Color.FromArgb(255, 108, 203, 95) : Color.FromArgb(255, 15, 123, 15);
            Color downCol = _darkTaskbar ? Color.FromArgb(255, 96, 205, 255) : Color.FromArgb(255, 0, 103, 192);
            Color cpuCol = _cpuPct >= 85 ? Color.FromArgb(255, 235, 80, 80) : (_darkTaskbar ? Color.FromArgb(255, 255, 202, 102) : Color.FromArgb(255, 180, 95, 0));
            Color ramCol = _ramPct >= 85 ? Color.FromArgb(255, 235, 80, 80) : (_darkTaskbar ? Color.FromArgb(255, 190, 166, 255) : Color.FromArgb(255, 95, 55, 190));

            float divX = 86f * s;
            float lineH = 15f * s;
            float yTop = (h - lineH * 2f) / 2f;
            float yBot = yTop + lineH;

            using (var pen = new Pen(divider, 1f))
                g.DrawLine(pen, divX, 7f * s, divX, h - 7f * s);

            using (var brFg = new SolidBrush(fg))
            using (var brMuted = new SolidBrush(muted))
            using (var brUp = new SolidBrush(upCol))
            using (var brDown = new SolidBrush(downCol))
            using (var brCpu = new SolidBrush(cpuCol))
            using (var brRam = new SolidBrush(ramCol))
            {
                g.DrawString("↑", _labelFont, brUp, new RectangleF(4f * s, yTop, 14f * s, lineH), _leftFmt);
                g.DrawString(FormatSpeed(_upBps), _textFont, brFg, new RectangleF(16f * s, yTop, 65f * s, lineH), _rightFmt);

                g.DrawString("↓", _labelFont, brDown, new RectangleF(4f * s, yBot, 14f * s, lineH), _leftFmt);
                g.DrawString(FormatSpeed(_downBps), _textFont, brFg, new RectangleF(16f * s, yBot, 65f * s, lineH), _rightFmt);

                float rx = divX + 6f * s;
                float valW = w - (rx + 24f * s) - 4f * s;
                g.DrawString("CPU", _labelFont, brMuted, new RectangleF(rx, yTop, 28f * s, lineH), _leftFmt);
                g.DrawString(_cpuPct + "%", _textFont, brCpu, new RectangleF(rx + 24f * s, yTop, Math.Max(28f * s, valW), lineH), _rightFmt);

                g.DrawString("RAM", _labelFont, brMuted, new RectangleF(rx, yBot, 28f * s, lineH), _leftFmt);
                g.DrawString(_ramPct + "%", _textFont, brRam, new RectangleF(rx + 24f * s, yBot, Math.Max(28f * s, valW), lineH), _rightFmt);
            }
        }

        private string FormatSpeed(double bytesPerSec)
        {
            if (_useBits)
            {
                double bits = bytesPerSec * 8.0;
                if (bits >= 1e6) return (bits / 1e6).ToString("0.0") + "M";
                if (bits >= 1e3) return (bits / 1e3).ToString("0") + "K";
                return bits.ToString("0") + "b";
            }
            if (bytesPerSec >= 1048576.0) return (bytesPerSec / 1048576.0).ToString("0.0") + " MB/s";
            if (bytesPerSec >= 1024.0) return (bytesPerSec / 1024.0).ToString("0.0") + " KB/s";
            return bytesPerSec.ToString("0") + " B/s";
        }

        private static string FormatBytes(long b)
        {
            if (b >= 1073741824L) return (b / 1073741824.0).ToString("0.00") + " GB";
            if (b >= 1048576L) return (b / 1048576.0).ToString("0.0") + " MB";
            if (b >= 1024L) return (b / 1024.0).ToString("0.0") + " KB";
            return b + " B";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { SystemEvents.UserPreferenceChanged -= OnUserPrefChanged; } catch { }
                _timer.Stop();
                _timer.Dispose();
                _tooltip.Dispose();
                if (_backBmp != null) { _backBmp.Dispose(); _backBmp = null; }
                if (_textFont != null) { _textFont.Dispose(); _textFont = null; }
                if (_labelFont != null) { _labelFont.Dispose(); _labelFont = null; }
                _rightFmt.Dispose();
                _leftFmt.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
