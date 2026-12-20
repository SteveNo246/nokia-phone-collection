using System.Globalization;
using System.Text.Json;
using NokiaPhoneCollection.Core.Data;
using NokiaPhoneCollection.Core.Models;

namespace NokiaPhoneCollection.Core.Services;

public class ImportExportService
{
    private readonly AppDbContext _db;

    public ImportExportService(AppDbContext db) => _db = db;

    public async Task<int> ImportCsvAsync(string csvPath, CancellationToken ct = default)
    {
        var lines = await File.ReadAllLinesAsync(csvPath, ct);
        if (lines.Length < 2) return 0;

        var headers = lines[0].Split(',').Select(h => h.Trim().Trim('"')).ToArray();
        var count = 0;

        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;

            var values = ParseCsvLine(lines[i]);
            var row = new Dictionary<string, string>();
            for (int j = 0; j < Math.Min(headers.Length, values.Length); j++)
                row[headers[j]] = values[j];

            var phone = new Phone
            {
                Model = GetVal(row, "HB.name") ?? "Unknown",
                RmNumber = GetVal(row, "HB.model_number"),
                Imei1 = GetVal(row, "HB.serial_number"),
                Notes = GetVal(row, "HB.notes"),
                IsEngineering = GetBool(row, "HB.insured"),
                IsScrapped = GetBool(row, "HB.archived"),
            };

            // Extract tags for status flags
            var tags = GetVal(row, "HB.tags") ?? "";
            phone.IsDead = tags.Contains("不可开机");
            phone.HasBox = tags.Contains("带盒子");
            if (tags.Contains("S30+")) phone.OperatingSystem = "S30+";
            else if (tags.Contains("YunOS")) phone.OperatingSystem = "YunOS";
            else if (tags.Contains("Android")) phone.OperatingSystem = "Android GAFP";

            // Extract custom fields from notes
            ExtractFieldFromNotes(phone);

            _db.Phones.Add(phone);
            count++;

            if (count % 50 == 0)
                await _db.SaveChangesAsync(ct);
        }

        await _db.SaveChangesAsync(ct);
        return count;
    }

    public async Task<int> ImportFirmwareJsonAsync(string jsonPath, CancellationToken ct = default)
    {
        var json = await File.ReadAllTextAsync(jsonPath, ct);
        var firmwareList = JsonSerializer.Deserialize<List<Firmware>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (firmwareList == null || firmwareList.Count == 0) return 0;

        _db.FirmwareEntries.AddRange(firmwareList);
        await _db.SaveChangesAsync(ct);
        return firmwareList.Count;
    }

    public async Task ExportPhonesJsonAsync(string outputPath, CancellationToken ct = default)
    {
        var phones = _db.Phones.ToList();
        var json = JsonSerializer.Serialize(phones, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(outputPath, json, ct);
    }

    private static void ExtractFieldFromNotes(Phone phone)
    {
        if (string.IsNullOrEmpty(phone.Notes)) return;

        var parts = phone.Notes.Split(';');
        var cleanNotes = new List<string>();

        foreach (var part in parts)
        {
            var kv = part.Trim().Split(':', 2);
            if (kv.Length == 2)
            {
                var key = kv[0].Trim();
                var val = kv[1].Trim();
                switch (key)
                {
                    case "产品代码": phone.ProductCode = val; break;
                    case "系统版本": phone.OsVersion = val; break;
                    case "固件版本": phone.FirmwareVersion = val; break;
                    case "IMEI2": phone.Imei2 = val; break;
                    case "代号": phone.Codename = val; break;
                    default: cleanNotes.Add(part.Trim()); break;
                }
            }
            else
            {
                cleanNotes.Add(part.Trim());
            }
        }

        phone.Notes = cleanNotes.Count > 0 ? string.Join("; ", cleanNotes.Where(n => !string.IsNullOrEmpty(n))) : null;
    }

    private static string? GetVal(Dictionary<string, string> row, string key)
        => row.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val) ? val : null;

    private static bool GetBool(Dictionary<string, string> row, string key)
        => row.TryGetValue(key, out var val) && val.Equals("true", StringComparison.OrdinalIgnoreCase);

    private static string[] ParseCsvLine(string line)
    {
        var result = new List<string>();
        var current = new System.Text.StringBuilder();
        bool inQuotes = false;

        foreach (char c in line)
        {
            if (c == '"') { inQuotes = !inQuotes; }
            else if (c == ',' && !inQuotes) { result.Add(current.ToString()); current.Clear(); }
            else { current.Append(c); }
        }
        result.Add(current.ToString());
        return result.ToArray();
    }
}
