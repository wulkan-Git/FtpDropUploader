using System.Reflection;

namespace FtpDropUploader.Ui;

internal static class AppIcon
{
    private const string ResourceName = "FtpDropUploader.ftp.ico";

    public static Icon Load()
    {
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName);
            if (stream is not null)
            {
                using var icon = new Icon(stream);
                return (Icon)icon.Clone();
            }
        }
        catch
        {
            // Если ресурс повреждён, пробуем взять иконку из исполняемого файла.
        }

        try
        {
            using var associatedIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (associatedIcon is not null)
                return (Icon)associatedIcon.Clone();
        }
        catch
        {
            // Последний безопасный вариант находится ниже.
        }

        return (Icon)SystemIcons.Application.Clone();
    }
}
