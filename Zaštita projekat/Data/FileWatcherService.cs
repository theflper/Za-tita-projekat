namespace Zaštita_projekat.Data;

public sealed class FileWatcherService : IDisposable
{
    private readonly object syncRoot = new();
    private readonly HashSet<string> pendingFiles = new(StringComparer.OrdinalIgnoreCase);
    private FileSystemWatcher? watcher;
    private Func<string, CancellationToken, Task>? sendFileAsync;
    private CancellationToken cancellationToken;

    public bool IsRunning
    {
        get
        {
            lock (syncRoot)
            {
                return watcher?.EnableRaisingEvents == true;
            }
        }
    }

    public void Start(
        string targetDirectory,
        Func<string, CancellationToken, Task> sendFileAsync,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetDirectory);
        ArgumentNullException.ThrowIfNull(sendFileAsync);

        Directory.CreateDirectory(targetDirectory);
        Stop();

        lock (syncRoot)
        {
            this.sendFileAsync = sendFileAsync;
            this.cancellationToken = cancellationToken;
            watcher = new FileSystemWatcher(targetDirectory)
            {
                Filter = "*",
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite,
                IncludeSubdirectories = false,
                EnableRaisingEvents = true
            };
            watcher.Created += Watcher_Created;
        }
    }

    public void Stop()
    {
        FileSystemWatcher? watcherToDispose;

        lock (syncRoot)
        {
            watcherToDispose = watcher;
            watcher = null;
            sendFileAsync = null;
            pendingFiles.Clear();
        }

        if (watcherToDispose is not null)
        {
            watcherToDispose.EnableRaisingEvents = false;
            watcherToDispose.Created -= Watcher_Created;
            watcherToDispose.Dispose();
        }
    }

    public void Dispose()
    {
        Stop();
    }

    private void Watcher_Created(object sender, FileSystemEventArgs e)
    {
        _ = ProcessCreatedFileAsync(e.FullPath);
    }

    private async Task ProcessCreatedFileAsync(string filePath)
    {
        Func<string, CancellationToken, Task>? sender;
        CancellationToken token;

        lock (syncRoot)
        {
            if (!pendingFiles.Add(filePath))
            {
                return;
            }

            sender = sendFileAsync;
            token = cancellationToken;
        }

        try
        {
            if (sender is null || !await WaitUntilFileIsReadyAsync(filePath, token))
            {
                return;
            }

            await sender(filePath, token);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            lock (syncRoot)
            {
                pendingFiles.Remove(filePath);
            }
        }
    }

    private static async Task<bool> WaitUntilFileIsReadyAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!File.Exists(filePath))
            {
                return false;
            }

            try
            {
                using FileStream stream = new(
                    filePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read);
                return stream.Length >= 0;
            }
            catch (IOException)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(250), cancellationToken);
            }
        }

        return false;
    }
}
