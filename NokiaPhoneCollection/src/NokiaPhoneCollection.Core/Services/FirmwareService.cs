using Microsoft.EntityFrameworkCore;
using NokiaPhoneCollection.Core.Data;
using NokiaPhoneCollection.Core.Models;

namespace NokiaPhoneCollection.Core.Services;

public class FirmwareService : IFirmwareService
{
    private readonly AppDbContext _db;

    public FirmwareService(AppDbContext db) => _db = db;

    public async Task<List<Firmware>> SearchAsync(string query, string? typeFilter = null, CancellationToken ct = default)
    {
        var q = _db.FirmwareEntries.AsQueryable();

        if (!string.IsNullOrWhiteSpace(typeFilter))
            q = q.Where(f => f.Type == typeFilter);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLower();
            q = q.Where(f =>
                f.Type.ToLower().Contains(term) ||
                f.Code.ToLower().Contains(term) ||
                (f.Description != null && f.Description.ToLower().Contains(term)));
        }

        return await q.OrderBy(f => f.Type).ThenBy(f => f.Code).Take(500).ToListAsync(ct);
    }

    public async Task<List<string>> GetDistinctTypesAsync(CancellationToken ct = default)
        => await _db.FirmwareEntries.Select(f => f.Type).Distinct().OrderBy(t => t).ToListAsync(ct);

    public async Task<int> GetCountAsync(CancellationToken ct = default)
        => await _db.FirmwareEntries.CountAsync(ct);
}
