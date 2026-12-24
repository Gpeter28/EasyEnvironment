using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using EasyEnvironment.Desktop;
using EasyEnvironment.Desktop.Models;
using EasyEnvironment.Desktop.Services;
using Peter28.Tools;

namespace EasyEnvironment.Checks;

internal static class Program
{
    private static int checks;

    [STAThread]
    private static void Main()
    {
        var root = Path.Combine(Path.GetTempPath(), "EasyEnvironment-Checks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Check(ScanPathTools.IsSteamGame("Steam App 123", "", ""), "Steam registry ID excluded");
            Check(ScanPathTools.IsSteamGame("game", @"D:\Library\steamapps\common\Game", ""), "Steam library excluded");
            Check(ScanPathTools.IsSteamGame("game", "", "steam://uninstall/123"), "Steam URL excluded");
            Check(!ScanPathTools.IsSteamGame("Steam", @"D:\Steam", ""), "Steam client retained");
            Check(!ScanPathTools.IsWithin(@"C:\ToolsExtra\app", new[] { @"C:\Tools" }), "Scope respects directory boundary");
            Check(ScanPathTools.IsWithin(@"C:\Tools\app", new[] { @"c:\tools" }), "Scope is case insensitive");
            Expect<InvalidOperationException>(() => new InventoryScanner().Scan(new ScanOptions(), null, default), "Consent required");
            var python = Path.Combine(root, "python.exe");
            File.Copy(typeof(Program).Assembly.Location, python);
            var gameFolder = Path.Combine(root, "steamapps", "common", "Game");
            Directory.CreateDirectory(gameFolder);
            File.Copy(python, Path.Combine(gameFolder, "game.exe"));
            var nested = Path.Combine(root, "Nested");
            Directory.CreateDirectory(nested);
            File.Copy(python, Path.Combine(nested, "node.exe"));
            var options = new ScanOptions { ConsentGranted = true, ReadInstalledSoftware = false,
                ReadDevelopmentEnvironments = true, ReadDirectories = true, Roots = new[] { root }, MaxDepth = 4 };
            var scan = new InventoryScanner().Scan(options, null, default);
            Check(scan.Items.Count == 2, "Find Python and Node fixtures, exclude game");
            Check(scan.Items.Any(x => x.Name == "Python") && scan.Items.Any(x => x.Name == "Node.js"), "Classify multiple environments");
            options.MaxDepth = 0;
            Check(scan.Options.MaxDepth == 4, "Snapshot preserves original scan configuration");
            var limited = new InventoryScanner().Scan(options, null, default);
            Check(limited.Items.Count == 1 && limited.Warnings.Count > 0, "Depth truncation reported");
            options.MaxDepth = 4;
            options.MaxDirectories = 1;
            Check(new InventoryScanner().Scan(options, null, default).Warnings.Count > 0, "Directory budget truncation reported");
            using var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            Expect<OperationCanceledException>(() => new InventoryScanner().Scan(options, null, cancelled.Token), "Cancellation honored");
            var jsonPath = Path.Combine(root, "inventory.json");
            SnapshotTools.Save(scan, jsonPath, false);
            using var json = JsonDocument.Parse(File.ReadAllBytes(jsonPath));
            Check(json.RootElement.GetProperty("items").GetArrayLength() == 2, "JSON round trip");
            Check(json.RootElement.GetProperty("schemaVersion").GetInt32() == 1, "Versioned schema");
            var zipPath = Path.Combine(root, "snapshot.eesnapshot");
            SnapshotTools.Save(scan, zipPath, true);
            SnapshotTools.Save(scan, zipPath, true);
            using (var zip = ZipFile.OpenRead(zipPath))
            {
                Check(zip.Entries.Count == 3, "Snapshot contains only manifest, checksum and explanation");
                using var content = zip.GetEntry("manifest.json")!.Open();
                using var bytes = new MemoryStream();
                content.CopyTo(bytes);
                using var hashes = JsonDocument.Parse(zip.GetEntry("checksums.json")!.Open());
                Check(hashes.RootElement.GetProperty("manifest.json").GetString() == Convert.ToHexString(SHA256.HashData(bytes.ToArray())), "Snapshot checksum verified");
            }
            Check(!Directory.EnumerateFiles(root, "*.tmp").Any(), "No temporary export files left");
            var importedJson = SnapshotReaderTools.Load(jsonPath);
            var importedZip = SnapshotReaderTools.Load(zipPath);
            Check(importedJson.Items.Count == scan.Items.Count && importedJson.CreatedAt == scan.CreatedAt, "Load JSON preserves items and original time");
            Check(importedZip.Items.Count == scan.Items.Count && importedZip.Options.MaxDepth == scan.Options.MaxDepth, "Load snapshot validates and preserves configuration");
            var reexport = Path.Combine(root, "reexport.json");
            SnapshotTools.Save(importedZip, reexport, false);
            Check(File.ReadAllText(reexport) == File.ReadAllText(jsonPath), "Import then re-export preserves all data");
            var invalid = Path.Combine(root, "invalid.json");
            File.WriteAllText(invalid, "{}");
            Expect<InvalidDataException>(() => SnapshotReaderTools.Load(invalid), "Reject unrelated JSON instead of using defaults");
            File.WriteAllText(invalid, "{broken");
            Expect<InvalidDataException>(() => SnapshotReaderTools.Load(invalid), "Reject malformed JSON");
            File.WriteAllText(invalid, File.ReadAllText(jsonPath).Replace("\"schemaVersion\": 1", "\"schemaVersion\": 99"));
            Expect<InvalidDataException>(() => SnapshotReaderTools.Load(invalid), "Reject unsupported schema");
            File.WriteAllText(invalid, File.ReadAllText(jsonPath).Replace("\"schemaVersion\": 1", "\"schemaVersion\": 1, \"schemaVersion\": 1"));
            Expect<InvalidDataException>(() => SnapshotReaderTools.Load(invalid), "Reject ambiguous duplicate fields");
            var nullItems = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(jsonPath))!;
            nullItems["items"] = new System.Text.Json.Nodes.JsonArray((System.Text.Json.Nodes.JsonNode?)null);
            File.WriteAllText(invalid, nullItems.ToJsonString());
            Expect<InvalidDataException>(() => SnapshotReaderTools.Load(invalid), "Reject null inventory item");
            File.WriteAllText(invalid, File.ReadAllText(jsonPath), new System.Text.UTF8Encoding(true));
            Check(SnapshotReaderTools.Load(invalid).Items.Count == 2, "Accept UTF-8 BOM JSON");
            var badZip = Path.Combine(root, "bad.eesnapshot");
            File.Copy(zipPath, badZip);
            using (var archive = ZipFile.Open(badZip, ZipArchiveMode.Update))
            {
                archive.GetEntry("manifest.json")!.Delete();
                using var writer = new StreamWriter(archive.CreateEntry("manifest.json").Open());
                writer.Write("{}");
            }
            Expect<InvalidDataException>(() => SnapshotReaderTools.Load(badZip), "Reject tampered snapshot checksum");
            File.Copy(zipPath, badZip, true);
            using (var archive = ZipFile.Open(badZip, ZipArchiveMode.Update)) archive.GetEntry("checksums.json")!.Delete();
            Expect<InvalidDataException>(() => SnapshotReaderTools.Load(badZip), "Reject snapshot without checksums");
            File.Copy(zipPath, badZip, true);
            using (var archive = ZipFile.Open(badZip, ZipArchiveMode.Update)) archive.CreateEntry("../outside.txt");
            Expect<InvalidDataException>(() => SnapshotReaderTools.Load(badZip), "Reject unexpected archive paths without extraction");
            File.Copy(zipPath, badZip, true);
            using (var archive = ZipFile.Open(badZip, ZipArchiveMode.Update))
            {
                archive.GetEntry("README.txt")!.Delete();
                archive.CreateEntry("manifest.json");
            }
            Expect<InvalidDataException>(() => SnapshotReaderTools.Load(badZip), "Reject duplicate ZIP entries");
            using (var oversized = File.Create(invalid)) oversized.SetLength(32L * 1024 * 1024 + 1);
            Expect<InvalidDataException>(() => SnapshotReaderTools.Load(invalid), "Reject oversized input");
            var window = new MainWindow();
            window.Measure(new System.Windows.Size(1180, 820));
            window.Arrange(new System.Windows.Rect(0, 0, 1180, 820));
            Check(window.Content != null, "WPF window initializes and lays out");
            Check(window.FindName("ImportButton") is System.Windows.Controls.Button { IsEnabled: true }, "Import entry available before scanning");
            window.Close();
            Console.WriteLine($"PASS: {checks} checks. Only temporary fixtures were scanned.");
        }
        finally
        {
            var resolved = Path.GetFullPath(root);
            if (resolved.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase)
                && Path.GetFileName(resolved).StartsWith("EasyEnvironment-Checks-", StringComparison.Ordinal)) Directory.Delete(resolved, true);
        }
    }

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException("FAIL: " + name);
        checks++;
        Console.WriteLine("PASS: " + name);
    }

    private static void Expect<T>(Action action, string name) where T : Exception
    {
        try { action(); }
        catch (T) { Check(true, name); return; }
        throw new InvalidOperationException("Expected exception: " + name);
    }
}
