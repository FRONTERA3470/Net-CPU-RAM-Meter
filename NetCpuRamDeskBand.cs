using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NetCpuRamDeskBand
{
    [ComVisible(true)]
    [Guid(ComGuids.DeskBandClsidString)]
    [ProgId("NetCpuRamDeskBand.Monitor")]
    [ClassInterface(ClassInterfaceType.None)]
    public class NetCpuRamDeskBand :
        IOleWindow,
        IDockingWindow,
        IDeskBand,
        IDeskBand2,
        IObjectWithSite,
        IInputObject,
        IPersist,
        IPersistStream,
        IContextMenu
    {
        private const int S_OK = 0;
        private const int S_FALSE = 1;
        private const int E_FAIL = unchecked((int)0x80004005);
        private const int E_NOINTERFACE = unchecked((int)0x80004002);
        private const int E_NOTIMPL = unchecked((int)0x80004001);

        private const uint MF_STRING = 0x00000000;
        private const uint MF_BYPOSITION = 0x00000400;
        private const uint MF_SEPARATOR = 0x00000800;
        private const uint MF_CHECKED = 0x00000008;

        private const uint CmdBytes = 0;
        private const uint CmdBits = 1;
        private const uint Cmd1s = 2;
        private const uint Cmd2s = 3;
        private const uint Cmd3s = 4;
        private const uint CmdReset = 5;
        private const uint CmdTaskMgr = 6;
        private const uint CmdCount = 7;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool InsertMenu(IntPtr hMenu, uint uPosition, uint uFlags, UIntPtr uIDNewItem, string lpNewItem);

        [DllImport("user32.dll")]
        private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        private object _site;
        private DeskBandControl _control;
        private bool _compositionEnabled = true;

        public NetCpuRamDeskBand()
        {
            _control = new DeskBandControl();
            _control.CreateControl();
        }

        // === IOleWindow / IDockingWindow ===
        public int GetWindow(out IntPtr phwnd)
        {
            phwnd = _control != null ? _control.Handle : IntPtr.Zero;
            return S_OK;
        }

        public int ContextSensitiveHelp(bool fEnterMode)
        {
            return E_NOTIMPL;
        }

        public int ShowDW(bool fShow)
        {
            if (_control != null)
            {
                if (fShow) _control.Show();
                else _control.Hide();
            }
            return S_OK;
        }

        public int CloseDW(uint dwReserved)
        {
            if (_control != null)
            {
                _control.Hide();
                _control.Dispose();
                _control = null;
            }
            return S_OK;
        }

        public int ResizeBorderDW(ref RECT prcBorder, object punkToolbarSite, bool fReserved)
        {
            return E_NOTIMPL;
        }

        // === IDeskBand ===
        public int GetBandInfo(uint dwBandID, uint dwViewMode, ref DESKBANDINFO pdbi)
        {
            int w = _control != null ? _control.GetDesiredWidthPx() : 156;
            int h = _control != null ? _control.GetDesiredHeightPx() : 36;

            if ((pdbi.dwMask & DBIM.MINSIZE) != 0)
            {
                pdbi.ptMinSize.x = w;
                pdbi.ptMinSize.y = h;
            }
            if ((pdbi.dwMask & DBIM.MAXSIZE) != 0)
            {
                pdbi.ptMaxSize.x = w;
                pdbi.ptMaxSize.y = -1;
            }
            if ((pdbi.dwMask & DBIM.INTEGRAL) != 0)
            {
                pdbi.ptIntegral.x = 1;
                pdbi.ptIntegral.y = 1;
            }
            if ((pdbi.dwMask & DBIM.ACTUAL) != 0)
            {
                pdbi.ptActual.x = w;
                pdbi.ptActual.y = h;
            }
            if ((pdbi.dwMask & DBIM.TITLE) != 0)
            {
                pdbi.dwMask &= ~DBIM.TITLE; // hide label next to readout
            }
            if ((pdbi.dwMask & DBIM.MODEFLAGS) != 0)
            {
                pdbi.dwModeFlags = DBIMF.FIXED | DBIMF.VARIABLEHEIGHT | DBIMF.NOMARGINS | DBIMF.NOGRIPPER;
            }
            return S_OK;
        }

        // === IDeskBand2 ===
        public int CanRenderComposited(out bool pfCanRenderComposited)
        {
            pfCanRenderComposited = true;
            return S_OK;
        }

        public int SetCompositionState(bool fCompositionEnabled)
        {
            _compositionEnabled = fCompositionEnabled;
            if (_control != null) _control.SetCompositionState(fCompositionEnabled);
            return S_OK;
        }

        public int GetCompositionState(out bool pfCompositionEnabled)
        {
            pfCompositionEnabled = _compositionEnabled;
            return S_OK;
        }

        // === IObjectWithSite ===
        public int SetSite(object pUnkSite)
        {
            if (_site != null)
            {
                if (Marshal.IsComObject(_site))
                {
                    try { Marshal.ReleaseComObject(_site); } catch { }
                }
                _site = null;
            }

            if (pUnkSite == null) return S_OK;

            _site = pUnkSite;
            var oleWin = pUnkSite as IOleWindow;
            if (oleWin != null && _control != null)
            {
                IntPtr parentHwnd;
                if (oleWin.GetWindow(out parentHwnd) == S_OK && parentHwnd != IntPtr.Zero)
                {
                    SetParent(_control.Handle, parentHwnd);
                    return S_OK;
                }
            }
            return E_FAIL;
        }

        public int GetSite(ref Guid riid, out IntPtr ppvSite)
        {
            ppvSite = IntPtr.Zero;
            if (_site == null) return E_FAIL;
            IntPtr pUnk = Marshal.GetIUnknownForObject(_site);
            int hr = Marshal.QueryInterface(pUnk, ref riid, out ppvSite);
            Marshal.Release(pUnk);
            return hr == 0 ? S_OK : E_NOINTERFACE;
        }

        // === IInputObject ===
        public int UIActivateIO(bool fActivate, IntPtr pMsg)
        {
            return S_OK;
        }

        public int HasFocusIO()
        {
            return (_control != null && _control.Focused) ? S_OK : S_FALSE;
        }

        public int TranslateAcceleratorIO(IntPtr pMsg)
        {
            return S_FALSE;
        }

        // === IPersist / IPersistStream ===
        public int GetClassID(out Guid pClassID)
        {
            pClassID = ComGuids.DeskBandClsid;
            return S_OK;
        }

        public int IsDirty() { return S_FALSE; }
        public int Load(object pStm) { return S_OK; }
        public int Save(object pStm, bool fClearDirty) { return S_OK; }
        public int GetSizeMax(out ulong pcbSize) { pcbSize = 0; return S_OK; }

        // === IContextMenu (shows right inside taskbar right-click menu!) ===
        public int QueryContextMenu(IntPtr hmenu, uint indexMenu, uint idCmdFirst, uint idCmdLast, uint uFlags)
        {
            if ((uFlags & 0x0000000F) != 0) return S_OK; // skip CMF_DEFAULTONLY

            uint pos = indexMenu;
            bool bits = _control != null && _control.UseBits;
            int iv = _control != null ? _control.IntervalMs : 1000;

            InsertMenu(hmenu, pos++, MF_BYPOSITION | MF_STRING | (!bits ? MF_CHECKED : 0u), new UIntPtr(idCmdFirst + CmdBytes), "Units: Bytes (KB/s, MB/s)");
            InsertMenu(hmenu, pos++, MF_BYPOSITION | MF_STRING | (bits ? MF_CHECKED : 0u), new UIntPtr(idCmdFirst + CmdBits), "Units: Bits (Kbps, Mbps)");
            InsertMenu(hmenu, pos++, MF_BYPOSITION | MF_SEPARATOR, UIntPtr.Zero, string.Empty);
            InsertMenu(hmenu, pos++, MF_BYPOSITION | MF_STRING | (iv == 1000 ? MF_CHECKED : 0u), new UIntPtr(idCmdFirst + Cmd1s), "Refresh: 1 second");
            InsertMenu(hmenu, pos++, MF_BYPOSITION | MF_STRING | (iv == 2000 ? MF_CHECKED : 0u), new UIntPtr(idCmdFirst + Cmd2s), "Refresh: 2 seconds");
            InsertMenu(hmenu, pos++, MF_BYPOSITION | MF_STRING | (iv == 3000 ? MF_CHECKED : 0u), new UIntPtr(idCmdFirst + Cmd3s), "Refresh: 3 seconds");
            InsertMenu(hmenu, pos++, MF_BYPOSITION | MF_SEPARATOR, UIntPtr.Zero, string.Empty);
            InsertMenu(hmenu, pos++, MF_BYPOSITION | MF_STRING, new UIntPtr(idCmdFirst + CmdReset), "Reset Session Totals");
            InsertMenu(hmenu, pos++, MF_BYPOSITION | MF_STRING, new UIntPtr(idCmdFirst + CmdTaskMgr), "Open Task Manager");

            return (int)CmdCount;
        }

        public int InvokeCommand(ref CMINVOKECOMMANDINFO pici)
        {
            long verb = pici.lpVerb.ToInt64();
            if (verb > 0xFFFF) return E_FAIL;

            switch ((uint)verb)
            {
                case CmdBytes: if (_control != null) _control.SetUnitsBits(false); break;
                case CmdBits: if (_control != null) _control.SetUnitsBits(true); break;
                case Cmd1s: if (_control != null) _control.SetIntervalMs(1000); break;
                case Cmd2s: if (_control != null) _control.SetIntervalMs(2000); break;
                case Cmd3s: if (_control != null) _control.SetIntervalMs(3000); break;
                case CmdReset: if (_control != null) _control.ResetSessionTotals(); break;
                case CmdTaskMgr: try { Process.Start("taskmgr.exe"); } catch { } break;
                default: return E_FAIL;
            }
            return S_OK;
        }

        public int GetCommandString(UIntPtr idCmd, uint uType, IntPtr pReserved, IntPtr pszName, uint cchMax)
        {
            return E_NOTIMPL;
        }

        // === COM Registration (invoked by RegAsm.exe) ===
        [ComRegisterFunction]
        public static void Register(Type t)
        {
            string clsid = "{" + ComGuids.DeskBandClsidString + "}";
            using (var rk = Registry.ClassesRoot.CreateSubKey(@"CLSID\" + clsid))
            {
                if (rk != null)
                {
                    rk.SetValue(null, "Net & CPU/RAM Monitor");
                    using (var cat = rk.CreateSubKey(@"Implemented Categories\" + ComGuids.CatidDeskBand)) { }
                }
            }
        }

        [ComUnregisterFunction]
        public static void Unregister(Type t)
        {
            string clsid = "{" + ComGuids.DeskBandClsidString + "}";
            try { Registry.ClassesRoot.DeleteSubKeyTree(@"CLSID\" + clsid, false); } catch { }
        }
    }
}
