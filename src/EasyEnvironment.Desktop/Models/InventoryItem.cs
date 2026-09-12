namespace EasyEnvironment.Desktop.Models;

public sealed class InventoryItem
{
    public string Name { get; set; } = "";
    public string Version { get; set; } = "未知";
    public string Category { get; set; } = "软件";
    public string Publisher { get; set; } = "";
    public string Location { get; set; } = "";
    public string Source { get; set; } = "";
    public string Scope { get; set; } = "";
    public string Evidence { get; set; } = "";
    public string RecoveryStatus { get; set; } = "仅记录；尚未匹配安装源";
}
