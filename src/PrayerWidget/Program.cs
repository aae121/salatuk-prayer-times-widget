using PrayerWidget;

static class Program
{
    [MTAThread]
    static void Main(string[] args)
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();

        if (args.Length == 0 || args[0] != "-RegisterProcessAsComServer")
            return; // Launched directly: nothing to show. The Widgets host activates us via COM.

        int hr = ComNative.CoRegisterClassObject(typeof(WidgetProvider).GUID, new WidgetProviderFactory<WidgetProvider>(),
            ComNative.CLSCTX_LOCAL_SERVER, ComNative.REGCLS_MULTIPLEUSE, out uint cookie);
        if (hr != 0) Environment.Exit(hr);

        WidgetProvider.NoWidgetsLeft.WaitOne();
        ComNative.CoRevokeClassObject(cookie);
    }
}
