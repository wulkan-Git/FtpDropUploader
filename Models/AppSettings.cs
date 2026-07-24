namespace FtpDropUploader.Models;

public enum TransferProtocol
{
    Ftp,
    FtpsExplicit
}

/// <summary>
/// Один сохранённый профиль FTP/FTPS-подключения.
/// </summary>
public sealed class AppSettings
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string ConnectionName { get; set; } = "Основной сервер";
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 21;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string RemoteDirectory { get; set; } = "/";
    public TransferProtocol Protocol { get; set; } = TransferProtocol.FtpsExplicit;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host) &&
        !string.IsNullOrWhiteSpace(Username) &&
        Port is > 0 and <= 65535;

    public AppSettings Clone() => new()
    {
        Id = Id,
        ConnectionName = ConnectionName,
        Host = Host,
        Port = Port,
        Username = Username,
        Password = Password,
        RemoteDirectory = RemoteDirectory,
        Protocol = Protocol
    };

    public override string ToString() => ConnectionName;
}

/// <summary>
/// Все сохранённые подключения и подключение, выбранное на главной форме.
/// </summary>
public sealed class ConnectionStore
{
    public string? SelectedConnectionId { get; set; }
    public List<AppSettings> Connections { get; set; } = [];

    public AppSettings? SelectedConnection =>
        Connections.FirstOrDefault(x =>
            string.Equals(x.Id, SelectedConnectionId, StringComparison.OrdinalIgnoreCase))
        ?? Connections.FirstOrDefault();

    public ConnectionStore Clone() => new()
    {
        SelectedConnectionId = SelectedConnectionId,
        Connections = Connections.Select(x => x.Clone()).ToList()
    };
}
