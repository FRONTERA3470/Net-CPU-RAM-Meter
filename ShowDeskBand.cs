using System;
using System.Runtime.InteropServices;

namespace ShowDeskBandHelper
{
    [ComImport]
    [Guid("E6442437-6C68-4F52-94DD-2CFED267EFB9")]
    internal class TrayDeskBandComObject { }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("6D67E846-5B9C-4DB8-9CBC-DDE12F4254F1")]
    internal interface ITrayDeskBand
    {
        [PreserveSig]
        int ShowDeskBand(ref Guid clsid);
        [PreserveSig]
        int HideDeskBand(ref Guid clsid);
        [PreserveSig]
        int IsDeskBandShown(ref Guid clsid);
        [PreserveSig]
        int DeskBandRegistrationChanged();
    }

    internal static class Program
    {
        private static readonly Guid BandClsid = new Guid("7C4F8E21-3B9A-4D62-A1C5-9E0F2B4D6A81");

        [STAThread]
        private static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0].ToLowerInvariant() : "show";
            ITrayDeskBand tray = null;
            try
            {
                tray = (ITrayDeskBand)new TrayDeskBandComObject();
                Guid g = BandClsid;

                if (mode == "hide")
                {
                    tray.HideDeskBand(ref g);
                    tray.DeskBandRegistrationChanged();
                    return 0;
                }

                tray.DeskBandRegistrationChanged();
                int hr = tray.ShowDeskBand(ref g);
                return hr == 0 ? 0 : 1;
            }
            catch
            {
                return 2;
            }
            finally
            {
                if (tray != null)
                {
                    try { Marshal.ReleaseComObject(tray); } catch { }
                }
            }
        }
    }
}
