using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using FtpDropUploader.Models;

namespace FtpDropUploader.Services;

/// <summary>
/// Загружает и сохраняет список серверов в LocalAppData.
/// Пароли каждого профиля шифруются Windows DPAPI.
/// </summary>
public sealed class SettingsService
{
    private const int CurrentVersion = 2;
    private readonly string _settingsPath;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public SettingsService()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WS-Soft",
            "FtpDropUploader");

        _settingsPath = Path.Combine(folder, "settings.json");
    }

    public string SettingsPath => _settingsPath;

    public ConnectionStore Load()
    {
        try
        {
            if (!File.Exists(_settingsPath))
                return new ConnectionStore();

            var json = File.ReadAllText(_settingsPath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
                return new ConnectionStore();

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            var hasConnectionsProperty = root.EnumerateObject().Any(property =>
                string.Equals(property.Name, "Connections", StringComparison.OrdinalIgnoreCase));

            var store = hasConnectionsProperty
                ? LoadCurrentFormat(json)
                : LoadLegacyFormat(json);

            NormalizeStore(store);

            if (!hasConnectionsProperty && store.Connections.Count > 0)
            {
                // Ошибка записи миграции не должна мешать использовать
                // успешно прочитанное старое подключение в текущем запуске.
                try
                {
                    Save(store);
                }
                catch
                {
                    // При следующем сохранении через форму файл будет записан снова.
                }
            }

            return store;
        }
        catch
        {
            // Повреждённый файл не должен мешать запуску программы.
            // Он сохраняется рядом для ручного восстановления.
            TryBackupBrokenSettings();
            return new ConnectionStore();
        }
    }

    public void Save(ConnectionStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        NormalizeStore(store);

        var stored = new StoredSettingsFile
        {
            Version = CurrentVersion,
            SelectedConnectionId = store.SelectedConnectionId,
            Connections = store.Connections.Select(ToStoredConnection).ToList()
        };

        var directory = Path.GetDirectoryName(_settingsPath)!;
        Directory.CreateDirectory(directory);

        var json = JsonSerializer.Serialize(stored, _jsonOptions);
        var temporary = _settingsPath + ".tmp";
        File.WriteAllText(temporary, json, new UTF8Encoding(false));
        File.Move(temporary, _settingsPath, true);
    }

    private ConnectionStore LoadCurrentFormat(string json)
    {
        var stored = JsonSerializer.Deserialize<StoredSettingsFile>(json, _jsonOptions)
            ?? new StoredSettingsFile();

        return new ConnectionStore
        {
            SelectedConnectionId = stored.SelectedConnectionId,
            Connections = (stored.Connections ?? [])
                .Select(FromStoredConnection)
                .ToList()
        };
    }

    private ConnectionStore LoadLegacyFormat(string json)
    {
        var legacy = JsonSerializer.Deserialize<StoredConnection>(json, _jsonOptions);
        if (legacy is null)
            return new ConnectionStore();

        var connection = FromStoredConnection(legacy);
        if (!connection.IsConfigured &&
            string.IsNullOrWhiteSpace(connection.Host) &&
            string.IsNullOrWhiteSpace(connection.Username))
        {
            return new ConnectionStore();
        }

        return new ConnectionStore
        {
            SelectedConnectionId = connection.Id,
            Connections = [connection]
        };
    }

    private static StoredConnection ToStoredConnection(AppSettings settings) => new()
    {
        Id = string.IsNullOrWhiteSpace(settings.Id) ? Guid.NewGuid().ToString("N") : settings.Id,
        ConnectionName = settings.ConnectionName.Trim(),
        Host = settings.Host.Trim(),
        Port = settings.Port,
        Username = settings.Username.Trim(),
        ProtectedPassword = DpapiProtector.Protect(settings.Password),
        RemoteDirectory = NormalizeRemoteDirectory(settings.RemoteDirectory),
        Protocol = settings.Protocol
    };

    private static AppSettings FromStoredConnection(StoredConnection stored) => new()
    {
        Id = string.IsNullOrWhiteSpace(stored.Id) ? Guid.NewGuid().ToString("N") : stored.Id,
        ConnectionName = string.IsNullOrWhiteSpace(stored.ConnectionName)
            ? "Основной сервер"
            : stored.ConnectionName.Trim(),
        Host = stored.Host?.Trim() ?? string.Empty,
        Port = stored.Port is > 0 and <= 65535 ? stored.Port : 21,
        Username = stored.Username?.Trim() ?? string.Empty,
        Password = DpapiProtector.Unprotect(stored.ProtectedPassword ?? string.Empty),
        RemoteDirectory = NormalizeRemoteDirectory(stored.RemoteDirectory),
        Protocol = stored.Protocol
    };

    private static void NormalizeStore(ConnectionStore store)
    {
        store.Connections ??= [];

        var usedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var connection in store.Connections)
        {
            connection.Id = EnsureUniqueId(connection.Id, usedIds);
            connection.ConnectionName = string.IsNullOrWhiteSpace(connection.ConnectionName)
                ? "Без названия"
                : connection.ConnectionName.Trim();
            connection.Host = connection.Host.Trim();
            connection.Username = connection.Username.Trim();
            connection.Port = connection.Port is > 0 and <= 65535 ? connection.Port : 21;
            connection.RemoteDirectory = NormalizeRemoteDirectory(connection.RemoteDirectory);
        }

        if (store.Connections.Count == 0)
        {
            store.SelectedConnectionId = null;
            return;
        }

        var selectedExists = store.Connections.Any(x =>
            string.Equals(x.Id, store.SelectedConnectionId, StringComparison.OrdinalIgnoreCase));

        if (!selectedExists)
            store.SelectedConnectionId = store.Connections[0].Id;
    }

    private static string EnsureUniqueId(string? id, HashSet<string> usedIds)
    {
        var candidate = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id.Trim();
        while (!usedIds.Add(candidate))
            candidate = Guid.NewGuid().ToString("N");
        return candidate;
    }

    private static string NormalizeRemoteDirectory(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return "/";

        var normalized = path.Trim().Replace('\\', '/');
        if (!normalized.StartsWith('/'))
            normalized = "/" + normalized;

        return normalized.Length > 1 ? normalized.TrimEnd('/') : normalized;
    }

    private void TryBackupBrokenSettings()
    {
        try
        {
            if (!File.Exists(_settingsPath))
                return;

            var backupPath = _settingsPath + $".broken-{DateTime.Now:yyyyMMdd-HHmmss}.bak";
            File.Copy(_settingsPath, backupPath, false);
        }
        catch
        {
            // Резервное копирование не критично для запуска.
        }
    }

    private sealed class StoredSettingsFile
    {
        public int Version { get; set; } = CurrentVersion;
        public string? SelectedConnectionId { get; set; }
        public List<StoredConnection>? Connections { get; set; } = [];
    }

    private sealed class StoredConnection
    {
        public string? Id { get; set; }
        public string? ConnectionName { get; set; }
        public string? Host { get; set; }
        public int Port { get; set; }
        public string? Username { get; set; }
        public string? ProtectedPassword { get; set; }
        public string? RemoteDirectory { get; set; }
        public TransferProtocol Protocol { get; set; }
    }
}

internal static class DpapiProtector
{
    private const int CryptProtectUiForbidden = 0x1;

    public static string Protect(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var encrypted = Transform(Encoding.UTF8.GetBytes(value), protect: true);
        return Convert.ToBase64String(encrypted);
    }

    public static string Unprotect(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        try
        {
            var decrypted = Transform(Convert.FromBase64String(value), protect: false);
            return Encoding.UTF8.GetString(decrypted);
        }
        catch
        {
            return string.Empty;
        }
    }

    private static byte[] Transform(byte[] input, bool protect)
    {
        var inputBlob = new DataBlob();
        var outputBlob = new DataBlob();

        try
        {
            inputBlob.Size = input.Length;
            inputBlob.Data = Marshal.AllocHGlobal(input.Length);
            Marshal.Copy(input, 0, inputBlob.Data, input.Length);

            var ok = protect
                ? CryptProtectData(ref inputBlob, "FtpDropUploader", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out outputBlob)
                : CryptUnprotectData(ref inputBlob, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out outputBlob);

            if (!ok)
                throw new Win32Exception(Marshal.GetLastWin32Error());

            var result = new byte[outputBlob.Size];
            Marshal.Copy(outputBlob.Data, result, 0, outputBlob.Size);
            return result;
        }
        finally
        {
            if (inputBlob.Data != IntPtr.Zero)
                Marshal.FreeHGlobal(inputBlob.Data);

            if (outputBlob.Data != IntPtr.Zero)
                LocalFree(outputBlob.Data);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob
    {
        public int Size;
        public IntPtr Data;
    }

    [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptProtectData(
        ref DataBlob dataIn,
        string? dataDescription,
        IntPtr optionalEntropy,
        IntPtr reserved,
        IntPtr promptStruct,
        int flags,
        out DataBlob dataOut);

    [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptUnprotectData(
        ref DataBlob dataIn,
        IntPtr dataDescription,
        IntPtr optionalEntropy,
        IntPtr reserved,
        IntPtr promptStruct,
        int flags,
        out DataBlob dataOut);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LocalFree(IntPtr memory);
}
