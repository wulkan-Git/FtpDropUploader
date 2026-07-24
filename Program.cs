using System.Runtime.InteropServices;
using FtpDropUploader.Forms;

namespace FtpDropUploader;

internal static class Program
{
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            SetCurrentProcessExplicitAppUserModelID("WS-Soft.FtpDropUploader");
        }
        catch
        {
            // Идентификатор нужен только для корректной группировки и значка панели задач.
        }

        Application.Run(new MainForm());
    }
}
