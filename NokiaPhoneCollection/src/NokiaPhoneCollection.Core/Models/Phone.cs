namespace NokiaPhoneCollection.Core.Models;

public class Phone
{
    public int Id { get; set; }
    public string Model { get; set; } = string.Empty;
    public string? RmNumber { get; set; }
    public string? ProductCode { get; set; }
    public string? OperatingSystem { get; set; }
    public string? OsVersion { get; set; }
    public string? FirmwareVersion { get; set; }
    public bool IsEngineering { get; set; }
    public string? Imei1 { get; set; }
    public string? Imei2 { get; set; }
    public string? Notes { get; set; }
    public bool IsDead { get; set; }
    public bool HasBox { get; set; }
    public bool IsScrapped { get; set; }
    public string? Color { get; set; }
    public string? Codename { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public string DisplayTitle => string.IsNullOrEmpty(RmNumber) ? Model : $"{Model} ({RmNumber})";

    public string StatusSummary
    {
        get
        {
            var parts = new List<string>();
            if (IsEngineering) parts.Add("工程机");
            if (IsDead) parts.Add("不可开机");
            if (HasBox) parts.Add("带盒子");
            if (IsScrapped) parts.Add("废案");
            return parts.Count > 0 ? string.Join(" · ", parts) : "正常";
        }
    }
}
