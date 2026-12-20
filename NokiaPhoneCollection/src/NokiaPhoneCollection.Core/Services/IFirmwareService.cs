using NokiaPhoneCollection.Core.Models;

namespace NokiaPhoneCollection.Core.Services;

public interface IFirmwareService
{
    Task<List<Firmware>> SearchAsync(string query, string? typeFilter = null, CancellationToken ct = default);
    Task<List<string>> GetDistinctTypesAsync(CancellationToken ct = default);
    Task<int> GetCountAsync(CancellationToken ct = default);
}
