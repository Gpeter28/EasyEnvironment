namespace EasyEnvironment.Desktop.Models;

public sealed class InventorySnapshot
{
    public int SchemaVersion { get; set; } = 1;
    public string Kind { get; set; } = "inventory-only";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string OperatingSystem { get; set; } = Environment.OSVersion.VersionString;
    public ScanOptions Options { get; set; } = new();
    public List<InventoryItem> Items { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public string Coverage { get; set; } = "限于所授权来源和扫描深度；不保证发现所有软件。排除 Steam 游戏及 steamapps 目录。";
}
