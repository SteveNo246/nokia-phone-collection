using Microsoft.EntityFrameworkCore;
using NokiaPhoneCollection.Core.Data;
using NokiaPhoneCollection.Core.Models;

namespace NokiaPhoneCollection.Core.Services;

public class PhoneService : IPhoneService
{
    private readonly AppDbContext _db;

    public PhoneService(AppDbContext db) => _db = db;

    public async Task<List<Phone>> GetAllAsync(CancellationToken ct = default)
        => await _db.Phones.OrderByDescending(p => p.UpdatedAt).ToListAsync(ct);

    public async Task<Phone?> GetByIdAsync(int id, CancellationToken ct = default)
        => await _db.Phones.FindAsync([id], ct);

    public async Task<List<Phone>> SearchAsync(string query, string? osFilter = null, bool? engineeringOnly = null, CancellationToken ct = default)
    {
        var q = _db.Phones.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLower();
            q = q.Where(p =>
                p.Model.ToLower().Contains(term) ||
                (p.RmNumber != null && p.RmNumber.ToLower().Contains(term)) ||
                (p.Imei1 != null && p.Imei1.Contains(term)) ||
                (p.Notes != null && p.Notes.ToLower().Contains(term)) ||
                (p.ProductCode != null && p.ProductCode.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(osFilter))
            q = q.Where(p => p.OperatingSystem == osFilter);

        if (engineeringOnly == true)
            q = q.Where(p => p.IsEngineering);

        return await q.OrderByDescending(p => p.UpdatedAt).ToListAsync(ct);
    }

    public async Task<Phone> AddAsync(Phone phone, CancellationToken ct = default)
    {
        phone.CreatedAt = DateTime.UtcNow;
        phone.UpdatedAt = DateTime.UtcNow;
        _db.Phones.Add(phone);
        await _db.SaveChangesAsync(ct);
        return phone;
    }

    public async Task UpdateAsync(Phone phone, CancellationToken ct = default)
    {
        phone.UpdatedAt = DateTime.UtcNow;
        _db.Phones.Update(phone);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var phone = await _db.Phones.FindAsync([id], ct)
            ?? throw new InvalidOperationException($"Phone with ID {id} not found");
        _db.Phones.Remove(phone);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<int> GetCountAsync(CancellationToken ct = default)
        => await _db.Phones.CountAsync(ct);
}
