using System.Runtime.InteropServices;
using Microsoft.Windows.Widgets.Providers;
using WinRT;

namespace PrayerWidget;

static class ComNative
{
    public const uint CLSCTX_LOCAL_SERVER = 0x4;
    public const uint REGCLS_MULTIPLEUSE = 0x1;
    public const int CLASS_E_NOAGGREGATION = unchecked((int)0x80040110);
    public const int E_NOINTERFACE = unchecked((int)0x80004002);
    public static readonly Guid IID_IUnknown = new("00000000-0000-0000-C000-000000000046");

    [DllImport("ole32.dll")]
    public static extern int CoRegisterClassObject(
        [MarshalAs(UnmanagedType.LPStruct)] Guid rclsid,
        [MarshalAs(UnmanagedType.IUnknown)] object pUnk,
        uint dwClsContext, uint flags, out uint lpdwRegister);

    [DllImport("ole32.dll")]
    public static extern int CoRevokeClassObject(uint dwRegister);
}

[ComImport, ComVisible(false), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("00000001-0000-0000-C000-000000000046")]
interface IClassFactory
{
    [PreserveSig] int CreateInstance(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppvObject);
    [PreserveSig] int LockServer(bool fLock);
}

/// <summary>COM class factory handing the Widgets host our provider (pattern from Microsoft's C# widget provider docs).</summary>
[ComVisible(true)]
class WidgetProviderFactory<T> : IClassFactory where T : IWidgetProvider, new()
{
    public int CreateInstance(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppvObject)
    {
        ppvObject = IntPtr.Zero;
        if (pUnkOuter != IntPtr.Zero) return ComNative.CLASS_E_NOAGGREGATION;
        if (riid != typeof(T).GUID && riid != ComNative.IID_IUnknown) return ComNative.E_NOINTERFACE;
        ppvObject = MarshalInspectable<IWidgetProvider>.FromManaged(new T());
        // Diagnostic: the host only sends customize requests through IWidgetProvider2.
        int hr = Marshal.QueryInterface(ppvObject, typeof(IWidgetProvider2).GUID, out var p2);
        if (hr == 0) Marshal.Release(p2);
        Log.Write($"Factory: riid={riid} IWidgetProvider2 QI hr=0x{hr:X8}");
        return 0;
    }

    public int LockServer(bool fLock) => 0;
}
