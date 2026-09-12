namespace EasyEnvironment.Desktop.Models;

public sealed class ScanOptions
{
    public bool ConsentGranted { get; set; }
    public bool ReadInstalledSoftware { get; set; } = true;
    public bool ReadDevelopmentEnvironments { get; set; } = true;
    public bool ReadDirectories { get; set; }
    public bool ReadEnvironmentLocations { get; set; }
    public bool IncludeUnknownLocations { get; set; }
    public string[] Roots { get; set; } = Array.Empty<string>();
    public int MaxDepth { get; set; } = 4;
    public int MaxDirectories { get; set; } = 30000;
}
