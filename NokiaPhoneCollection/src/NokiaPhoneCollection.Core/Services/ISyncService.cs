namespace NokiaPhoneCollection.Core.Services;

public interface ISyncService
{
    Task<bool> ExportSnapshotAsync(string oneDrivePath, CancellationToken ct = default);
    Task<bool> ImportSnapshotAsync(string oneDrivePath, CancellationToken ct = default);
    Task<DateTime?> GetSnapshotLastModifiedAsync(string oneDrivePath);
    string LocalDbPath { get; }
}
