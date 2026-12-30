using System;
using System.Runtime.InteropServices;

namespace NetCpuRamDeskBand
{
    public static class ComGuids
    {
        public const string DeskBandClsidString = "7C4F8E21-3B9A-4D62-A1C5-9E0F2B4D6A81";
        public static readonly Guid DeskBandClsid = new Guid(DeskBandClsidString);
        public const string CatidDeskBand = "{00021492-0000-0000-C000-000000000046}";
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINTL
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DESKBANDINFO
    {
        public DBIM dwMask;
        public POINTL ptMinSize;
        public POINTL ptMaxSize;
        public POINTL ptIntegral;
        public POINTL ptActual;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string wszTitle;
        public DBIMF dwModeFlags;
        public uint crBkgnd;
    }

    [Flags]
    public enum DBIM : uint
    {
        MINSIZE = 0x0001,
        MAXSIZE = 0x0002,
        INTEGRAL = 0x0004,
        ACTUAL = 0x0008,
        TITLE = 0x0010,
        MODEFLAGS = 0x0020,
        BKCOLOR = 0x0040
    }

    [Flags]
    public enum DBIMF : uint
    {
        NORMAL = 0x0000,
        FIXED = 0x0001,
        FIXEDBMP = 0x0004,
        VARIABLEHEIGHT = 0x0008,
        UNDELETEABLE = 0x0010,
        DEBOSSED = 0x0020,
        BKCOLOR = 0x0040,
        USECHEVRON = 0x0080,
        BREAK = 0x0100,
        ADDTOFRONT = 0x0200,
        TOPALIGN = 0x0400,
        NOGRIPPER = 0x0800,
        ALWAYSGRIPPER = 0x1000,
        NOMARGINS = 0x2000
    }

    [Flags]
    public enum GCS : uint
    {
        VERBA = 0x00000000,
        HELPTEXTA = 0x00000001,
        VALIDATEA = 0x00000002,
        VERBW = 0x00000004,
        HELPTEXTW = 0x00000005,
        VALIDATEW = 0x00000006
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct CMINVOKECOMMANDINFO
    {
        public int cbSize;
        public uint fMask;
        public IntPtr hwnd;
        public IntPtr lpVerb;
        public IntPtr lpParameters;
        public IntPtr lpDirectory;
        public int nShow;
        public uint dwHotKey;
        public IntPtr hIcon;
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("00000114-0000-0000-C000-000000000046")]
    public interface IOleWindow
    {
        [PreserveSig]
        int GetWindow(out IntPtr phwnd);
        [PreserveSig]
        int ContextSensitiveHelp([MarshalAs(UnmanagedType.Bool)] bool fEnterMode);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("012DD920-7B26-11D0-8CA9-00A0C92DBFE8")]
    public interface IDockingWindow
    {
        // IOleWindow
        [PreserveSig]
        int GetWindow(out IntPtr phwnd);
        [PreserveSig]
        int ContextSensitiveHelp([MarshalAs(UnmanagedType.Bool)] bool fEnterMode);
        // IDockingWindow
        [PreserveSig]
        int ShowDW([MarshalAs(UnmanagedType.Bool)] bool fShow);
        [PreserveSig]
        int CloseDW(uint dwReserved);
        [PreserveSig]
        int ResizeBorderDW(ref RECT prcBorder, [MarshalAs(UnmanagedType.IUnknown)] object punkToolbarSite, [MarshalAs(UnmanagedType.Bool)] bool fReserved);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("EB0FE172-1A3A-11D0-89B3-00A0C90A90AC")]
    public interface IDeskBand
    {
        // IOleWindow
        [PreserveSig]
        int GetWindow(out IntPtr phwnd);
        [PreserveSig]
        int ContextSensitiveHelp([MarshalAs(UnmanagedType.Bool)] bool fEnterMode);
        // IDockingWindow
        [PreserveSig]
        int ShowDW([MarshalAs(UnmanagedType.Bool)] bool fShow);
        [PreserveSig]
        int CloseDW(uint dwReserved);
        [PreserveSig]
        int ResizeBorderDW(ref RECT prcBorder, [MarshalAs(UnmanagedType.IUnknown)] object punkToolbarSite, [MarshalAs(UnmanagedType.Bool)] bool fReserved);
        // IDeskBand
        [PreserveSig]
        int GetBandInfo(uint dwBandID, uint dwViewMode, ref DESKBANDINFO pdbi);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("79D16DE4-ABEE-4021-8D9D-9169B261D657")]
    public interface IDeskBand2
    {
        // IOleWindow
        [PreserveSig]
        int GetWindow(out IntPtr phwnd);
        [PreserveSig]
        int ContextSensitiveHelp([MarshalAs(UnmanagedType.Bool)] bool fEnterMode);
        // IDockingWindow
        [PreserveSig]
        int ShowDW([MarshalAs(UnmanagedType.Bool)] bool fShow);
        [PreserveSig]
        int CloseDW(uint dwReserved);
        [PreserveSig]
        int ResizeBorderDW(ref RECT prcBorder, [MarshalAs(UnmanagedType.IUnknown)] object punkToolbarSite, [MarshalAs(UnmanagedType.Bool)] bool fReserved);
        // IDeskBand
        [PreserveSig]
        int GetBandInfo(uint dwBandID, uint dwViewMode, ref DESKBANDINFO pdbi);
        // IDeskBand2
        [PreserveSig]
        int CanRenderComposited([MarshalAs(UnmanagedType.Bool)] out bool pfCanRenderComposited);
        [PreserveSig]
        int SetCompositionState([MarshalAs(UnmanagedType.Bool)] bool fCompositionEnabled);
        [PreserveSig]
        int GetCompositionState([MarshalAs(UnmanagedType.Bool)] out bool pfCompositionEnabled);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("FC4801A3-2BA9-11CF-A229-00AA003D7352")]
    public interface IObjectWithSite
    {
        [PreserveSig]
        int SetSite([MarshalAs(UnmanagedType.IUnknown)] object pUnkSite);
        [PreserveSig]
        int GetSite(ref Guid riid, out IntPtr ppvSite);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("68284FAA-6A48-11D0-8C78-00C04FD918B4")]
    public interface IInputObject
    {
        [PreserveSig]
        int UIActivateIO([MarshalAs(UnmanagedType.Bool)] bool fActivate, IntPtr pMsg);
        [PreserveSig]
        int HasFocusIO();
        [PreserveSig]
        int TranslateAcceleratorIO(IntPtr pMsg);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("0000010C-0000-0000-C000-000000000046")]
    public interface IPersist
    {
        [PreserveSig]
        int GetClassID(out Guid pClassID);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("00000109-0000-0000-C000-000000000046")]
    public interface IPersistStream
    {
        // IPersist
        [PreserveSig]
        int GetClassID(out Guid pClassID);
        // IPersistStream
        [PreserveSig]
        int IsDirty();
        [PreserveSig]
        int Load([MarshalAs(UnmanagedType.Interface)] object pStm);
        [PreserveSig]
        int Save([MarshalAs(UnmanagedType.Interface)] object pStm, [MarshalAs(UnmanagedType.Bool)] bool fClearDirty);
        [PreserveSig]
        int GetSizeMax(out ulong pcbSize);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("000214E4-0000-0000-C000-000000000046")]
    public interface IContextMenu
    {
        [PreserveSig]
        int QueryContextMenu(IntPtr hmenu, uint indexMenu, uint idCmdFirst, uint idCmdLast, uint uFlags);
        [PreserveSig]
        int InvokeCommand(ref CMINVOKECOMMANDINFO pici);
        [PreserveSig]
        int GetCommandString(UIntPtr idCmd, uint uType, IntPtr pReserved, IntPtr pszName, uint cchMax);
    }
}
