namespace NokiaPhoneCollection.Core.Services;

public class SyncService : ISyncService
{
    private const string SnapshotFileName = "snapshot.db";
    private const string BackupFileName = "snapshot.db.bak";

    public string LocalDbPath { get; }

    public SyncService(string localDbPath)
    {
        LocalDbPath = localDbPath;
    }

    public async Task<bool> ExportSnapshotAsync(string oneDrivePath, CancellationToken ct = default)
    {
        var snapshotDir = Path.Combine(oneDrivePath, "NokiaPhoneCollection");
        Directory.CreateDirectory(snapshotDir);
        var snapshotPath = Path.Combine(snapshotDir, SnapshotFileName);

        if (!File.Exists(LocalDbPath))
            return false;

        // Copy local DB to OneDrive as snapshot (safe: DB should be closed/checkpointed before calling)
        await Task.Run(() => File.Copy(LocalDbPath, snapshotPath, overwrite: true), ct);
        return true;
    }

    public async Task<bool> ImportSnapshotAsync(string oneDrivePath, CancellationToken ct = default)
    {
        var snapshotPath = Path.Combine(oneDrivePath, "NokiaPhoneCollection", SnapshotFileName);

        if (!File.Exists(snapshotPath))
            return false;

        // Backup current local DB
        if (File.Exists(LocalDbPath))
        {
            var backupPath = LocalDbPath + ".bak";
            await Task.Run(() => File.Copy(LocalDbPath, backupPath, overwrite: true), ct);
        }

        // Overwrite local DB with snapshot
        await Task.Run(() => File.Copy(snapshotPath, LocalDbPath, overwrite: true), ct);
        return true;
    }

    public Task<DateTime?> GetSnapshotLastModifiedAsync(string oneDrivePath)
    {
        var snapshotPath = Path.Combine(oneDrivePath, "NokiaPhoneCollection", SnapshotFileName);
        if (!File.Exists(snapshotPath))
            return Task.FromResult<DateTime?>(null);

        return Task.FromResult<DateTime?>(File.GetLastWriteTimeUtc(snapshotPath));
    }
}
