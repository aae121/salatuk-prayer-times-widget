using PrayerWidget;

static class Program
{
    [MTAThread]
    static void Main(string[] args)
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();

        if (args.Length == 0 || args[0] != "-RegisterProcessAsComServer")
        {
            HowToAdd.Show(); // Opened from Start or the Store: explain where the widget lives.
            return;
        }

        int hr = ComNative.CoRegisterClassObject(typeof(WidgetProvider).GUID, new WidgetProviderFactory<WidgetProvider>(),
            ComNative.CLSCTX_LOCAL_SERVER, ComNative.REGCLS_MULTIPLEUSE, out uint cookie);
        if (hr != 0) Environment.Exit(hr);

        WidgetProvider.NoWidgetsLeft.WaitOne();
        ComNative.CoRevokeClassObject(cookie);
    }
}
