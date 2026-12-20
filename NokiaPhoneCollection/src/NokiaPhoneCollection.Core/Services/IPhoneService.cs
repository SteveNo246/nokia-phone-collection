using NokiaPhoneCollection.Core.Models;

namespace NokiaPhoneCollection.Core.Services;

public interface IPhoneService
{
    Task<List<Phone>> GetAllAsync(CancellationToken ct = default);
    Task<Phone?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<List<Phone>> SearchAsync(string query, string? osFilter = null, bool? engineeringOnly = null, CancellationToken ct = default);
    Task<Phone> AddAsync(Phone phone, CancellationToken ct = default);
    Task UpdateAsync(Phone phone, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<int> GetCountAsync(CancellationToken ct = default);
}
