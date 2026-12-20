namespace NokiaPhoneCollection.Core.Models;

public class Firmware
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
}
