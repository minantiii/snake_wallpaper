namespace SnakeWallpaper;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        SettingsStore.EnsureExists();
        SaveStore.EnsureExists();
        Application.Run(new Form1());
    }
}
