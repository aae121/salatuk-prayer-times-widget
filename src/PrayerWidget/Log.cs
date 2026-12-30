using Windows.Storage;

namespace PrayerWidget;

/// <summary>Small rolling text log in the app's local folder, for diagnosing the background provider.</summary>
static class Log
{
    static readonly object Gate = new();
    static readonly string PathName = System.IO.Path.Combine(ApplicationData.Current.LocalFolder.Path, "provider.log");

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                if (File.Exists(PathName) && new FileInfo(PathName).Length > 256 * 1024) File.Delete(PathName);
                File.AppendAllText(PathName, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
            }
        }
        catch (IOException) { }
    }
}
