using FluentFTP;
using FtpDropUploader.Models;

namespace FtpDropUploader.Services;

public sealed record UploadResult(int Index, bool Success, string Message);

public sealed class FtpUploadService
{
    public async Task TestConnectionAsync(AppSettings settings, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        await using var client = CreateClient(settings);
        await client.Connect(token);

        if (!client.IsConnected)
            throw new InvalidOperationException("Сервер не подтвердил подключение.");
    }

    public async Task<IReadOnlyList<UploadResult>> UploadBatchAsync(
        AppSettings settings,
        IReadOnlyList<string> files,
        Action<int, string>? statusChanged,
        Action<int, double>? progressChanged,
        CancellationToken token = default)
    {
        var results = new List<UploadResult>(files.Count);
        await using var client = CreateClient(settings);

        statusChanged?.Invoke(-1, "Подключение к серверу...");
        await client.Connect(token);

        for (var index = 0; index < files.Count; index++)
        {
            token.ThrowIfCancellationRequested();
            var localPath = files[index];
            statusChanged?.Invoke(index, "Загрузка...");
            progressChanged?.Invoke(index, 0);

            try
            {
                var remotePath = CombineRemotePath(settings.RemoteDirectory, Path.GetFileName(localPath));
                var progress = new Progress<FtpProgress>(p =>
                {
                    progressChanged?.Invoke(index, Math.Clamp(p.Progress * 100d, 0d, 100d));
                });

                var uploadStatus = await client.UploadFile(
                    localPath,
                    remotePath,
                    FtpRemoteExists.Overwrite,
                    true,
                    FtpVerify.None,
                    progress,
                    token);

                if (uploadStatus == FtpStatus.Success)
                {
                    progressChanged?.Invoke(index, 100);
                    statusChanged?.Invoke(index, "Загружен");
                    results.Add(new UploadResult(index, true, "Загружен"));
                }
                else
                {
                    statusChanged?.Invoke(index, "Не загружен");
                    results.Add(new UploadResult(index, false, uploadStatus.ToString()));
                }
            }
            catch (OperationCanceledException)
            {
                statusChanged?.Invoke(index, "Отменён");
                throw;
            }
            catch (Exception ex)
            {
                statusChanged?.Invoke(index, "Ошибка");
                results.Add(new UploadResult(index, false, MakeFriendlyMessage(ex)));
            }
        }

        return results;
    }

    private static AsyncFtpClient CreateClient(AppSettings settings)
    {
        var client = new AsyncFtpClient(
            settings.Host.Trim(),
            settings.Username.Trim(),
            settings.Password,
            settings.Port);

        client.Config.EncryptionMode = settings.Protocol == TransferProtocol.FtpsExplicit
            ? FtpEncryptionMode.Explicit
            : FtpEncryptionMode.None;

        client.Config.DataConnectionType = FtpDataConnectionType.AutoPassive;
        client.Config.ConnectTimeout = 15_000;
        client.Config.ReadTimeout = 30_000;
        client.Config.DataConnectionConnectTimeout = 15_000;
        client.Config.DataConnectionReadTimeout = 30_000;
        client.Config.SocketKeepAlive = true;
        client.Config.RetryAttempts = 3;
        client.Config.ValidateAnyCertificate = false;

        return client;
    }

    private static string CombineRemotePath(string directory, string fileName)
    {
        var safeName = fileName.Replace('\\', '_').Replace('/', '_');
        var normalized = string.IsNullOrWhiteSpace(directory)
            ? "/"
            : directory.Trim().Replace('\\', '/');

        if (!normalized.StartsWith('/'))
            normalized = "/" + normalized;

        normalized = normalized.TrimEnd('/');
        return normalized.Length == 0 ? "/" + safeName : normalized + "/" + safeName;
    }

    private static string MakeFriendlyMessage(Exception ex)
    {
        var message = ex.GetBaseException().Message;
        return string.IsNullOrWhiteSpace(message) ? ex.GetType().Name : message;
    }
}
