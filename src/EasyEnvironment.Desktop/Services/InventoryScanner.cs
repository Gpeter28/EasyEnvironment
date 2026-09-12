using System.IO;
using System.Security;
using EasyEnvironment.Desktop.Models;
using Peter28.Tools;

namespace EasyEnvironment.Desktop.Services;

public sealed class InventoryScanner
{
    public InventorySnapshot Scan(ScanOptions options, IProgress<string>? progress, CancellationToken token)
    {
        if (!options.ConsentGranted) throw new InvalidOperationException("需要先获得用户扫描授权。");
        if (options.MaxDepth < 0 || options.MaxDepth > 12 || options.MaxDirectories < 1) throw new ArgumentException("扫描深度需为 0–12，目录上限需为正数。");
        if (options.ReadDirectories && options.Roots.Length == 0) throw new ArgumentException("目录扫描必须选择磁盘或目录。");
        options = new ScanOptions
        {
            ConsentGranted = options.ConsentGranted, ReadInstalledSoftware = options.ReadInstalledSoftware,
            ReadDevelopmentEnvironments = options.ReadDevelopmentEnvironments, ReadDirectories = options.ReadDirectories,
            ReadEnvironmentLocations = options.ReadEnvironmentLocations, IncludeUnknownLocations = options.IncludeUnknownLocations,
            Roots = options.Roots.ToArray(), MaxDepth = options.MaxDepth, MaxDirectories = options.MaxDirectories
        };
        var result = new InventorySnapshot { Options = options };
        if (options.ReadInstalledSoftware)
        {
            progress?.Report("读取已授权的卸载注册表…");
            InstalledSoftwareTools.Collect(result, token);
        }
        var roots = new List<string>();
        if (options.ReadDirectories) roots.AddRange(options.Roots);
        if (options.ReadDevelopmentEnvironments)
            roots.AddRange(DevelopmentTools.KnownRoots(options.ReadEnvironmentLocations).Where(p => options.Roots.Length == 0 || ScanPathTools.IsWithin(p, options.Roots)));
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<(string Path, int Depth, bool Software)>();
        foreach (var root in roots.Distinct(StringComparer.OrdinalIgnoreCase))
            queue.Enqueue((root, 0, options.ReadDirectories && ScanPathTools.IsWithin(root, options.Roots)));
        while (queue.TryDequeue(out var current))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                if (!Directory.Exists(current.Path))
                {
                    if (options.Roots.Contains(current.Path, StringComparer.OrdinalIgnoreCase)) result.Warnings.Add($"所选路径不存在或不可访问：{current.Path}");
                    continue;
                }
                var normalized = ScanPathTools.Normalize(current.Path);
                if (visited.Contains(normalized)) continue;
                if (visited.Count >= options.MaxDirectories) { result.Warnings.Add("已达到目录数量上限，扫描提前结束。"); break; }
                if (ScanPathTools.IsSteamGame("", current.Path, "")) continue;
                if (ScanPathTools.IsLinked(current.Path)) { result.Warnings.Add($"已跳过链接目录：{current.Path}"); continue; }
                visited.Add(normalized);
                if (visited.Count % 50 == 1) progress?.Report($"已读取 {visited.Count} 个目录；发现 {result.Items.Count} 项。{current.Path}");
                foreach (var file in Directory.EnumerateFiles(current.Path))
                {
                    token.ThrowIfCancellationRequested();
                    if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) continue;
                    if (!file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && !file.EndsWith(".bat", StringComparison.OrdinalIgnoreCase)) continue;
                    var item = DevelopmentTools.FromExecutable(file, current.Software);
                    if (item != null && (options.ReadDevelopmentEnvironments || item.Category != "开发环境")) result.Items.Add(item);
                }
                if (options.ReadDevelopmentEnvironments) CollectDotnetVersion(current.Path, result);
                var children = Directory.EnumerateDirectories(current.Path).Where(p => !new[] { "steamapps", ".git", "node_modules", "$Recycle.Bin", "System Volume Information" }.Contains(Path.GetFileName(p), StringComparer.OrdinalIgnoreCase));
                if (current.Depth < options.MaxDepth)
                {
                    foreach (var child in children)
                    {
                        token.ThrowIfCancellationRequested();
                        if (queue.Count + visited.Count >= options.MaxDirectories) { result.Warnings.Add("目录队列达到上限，部分子目录未加入。"); break; }
                        queue.Enqueue((child, current.Depth + 1, current.Software));
                    }
                }
                else if (children.Any()) result.Warnings.Add($"达到深度限制：{current.Path}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
            { result.Warnings.Add($"目录未完整读取：{current.Path}：{ex.Message}"); }
        }
        result.Items = result.Items.GroupBy(x => $"{x.Name}|{x.Version}|{x.Location}|{x.Scope}", StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First()).OrderBy(x => x.Category).ThenBy(x => x.Name).ToList();
        result.Warnings = result.Warnings.Distinct().ToList();
        return result;
    }

    private static void CollectDotnetVersion(string path, InventorySnapshot snapshot)
    {
        var directory = new DirectoryInfo(path);
        var parent = directory.Parent;
        if (parent == null) return;
        var sdk = parent.Name.Equals("sdk", StringComparison.OrdinalIgnoreCase) && File.Exists(Path.Combine(path, "dotnet.dll"));
        var runtime = parent.Parent?.Name.Equals("shared", StringComparison.OrdinalIgnoreCase) == true
            && File.Exists(Path.Combine(path, parent.Name + ".deps.json"));
        if (sdk || runtime) snapshot.Items.Add(new InventoryItem { Name = sdk ? ".NET SDK" : parent.Name, Version = directory.Name,
            Category = "开发环境", Location = path, Source = ".NET 目录布局", Evidence = "版本目录及组件文件", Scope = "文件" });
    }
}
