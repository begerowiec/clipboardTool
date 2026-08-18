namespace ClipboardTool;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, "ClipboardTool.SingleInstance.Mutex", out var isNew);
        if (!isNew)
        {
            MessageBox.Show("ClipboardTool is already running (check the system tray icon).",
                "ClipboardTool", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());

        GC.KeepAlive(mutex);
    }
}
