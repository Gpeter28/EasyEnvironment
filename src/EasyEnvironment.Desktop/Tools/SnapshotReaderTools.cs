using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using EasyEnvironment.Desktop.Models;

namespace Peter28.Tools;

public static class SnapshotReaderTools
{
    private const int MaximumBytes = 32 * 1024 * 1024;
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static InventorySnapshot Load(string path)
    {
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (file.Length > MaximumBytes) throw new InvalidDataException("文件超过 32 MB，无法读取。");
            var extension = Path.GetExtension(path);
            byte[] json;
            if (extension.Equals(".json", StringComparison.OrdinalIgnoreCase)) json = ReadLimited(file, MaximumBytes);
            else if (extension.Equals(".eesnapshot", StringComparison.OrdinalIgnoreCase))
            {
                using var zip = new ZipArchive(file, ZipArchiveMode.Read);
                var allowed = new[] { "manifest.json", "checksums.json", "README.txt" };
                if (zip.Entries.Count > 3 || zip.Entries.Any(e => !allowed.Contains(e.FullName))
                    || zip.Entries.Select(e => e.FullName).Distinct(StringComparer.OrdinalIgnoreCase).Count() != zip.Entries.Count)
                    throw new InvalidDataException("快照含重复或不支持的条目。");
                var manifest = zip.GetEntry("manifest.json") ?? throw new InvalidDataException("快照缺少 manifest.json。");
                var checksums = zip.GetEntry("checksums.json") ?? throw new InvalidDataException("快照缺少 checksums.json。");
                using (var content = manifest.Open()) json = ReadLimited(content, MaximumBytes);
                using var checksumStream = checksums.Open();
                using var checksumDocument = JsonDocument.Parse(ReadLimited(checksumStream, 4096));
                ValidateUniqueProperties(checksumDocument.RootElement);
                if (checksumDocument.RootElement.ValueKind != JsonValueKind.Object
                    || !checksumDocument.RootElement.TryGetProperty("manifest.json", out var hash)
                    || hash.ValueKind != JsonValueKind.String
                    || !string.Equals(hash.GetString(), Convert.ToHexString(SHA256.HashData(json)), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("快照校验失败，清单可能损坏或已被修改。");
            }
            else throw new InvalidDataException("请选择 .json 或 .eesnapshot 文件。");
            return Parse(json);
        }
        catch (JsonException ex) { throw new InvalidDataException("JSON 格式或字段类型不正确。", ex); }
    }

    private static byte[] ReadLimited(Stream stream, int limit)
    {
        using var output = new MemoryStream();
        var buffer = new byte[8192];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (output.Length + read > limit) throw new InvalidDataException("文件或解压后的清单超过读取大小限制。");
            output.Write(buffer, 0, read);
        }
        return output.ToArray();
    }

    private static InventorySnapshot Parse(byte[] json)
    {
        // Accept UTF-8 JSON written by editors that include a BOM.
        var offset = json.Length >= 3 && json[0] == 0xEF && json[1] == 0xBB && json[2] == 0xBF ? 3 : 0;
        using var document = JsonDocument.Parse(json.AsMemory(offset));
        var root = document.RootElement;
        ValidateUniqueProperties(root);
        Require(root, "schemaVersion", "kind", "createdAt", "operatingSystem", "options", "items", "warnings", "coverage");
        if (root.GetProperty("schemaVersion").ValueKind != JsonValueKind.Number
            || !root.GetProperty("schemaVersion").TryGetInt32(out var version) || version != 1)
            throw new InvalidDataException("不支持此清单版本，目前只支持 schemaVersion = 1。");
        if (root.GetProperty("kind").ValueKind != JsonValueKind.String || root.GetProperty("kind").GetString() != "inventory-only") throw new InvalidDataException("不支持此快照类型。");
        Require(root.GetProperty("options"), "consentGranted", "readInstalledSoftware", "readDevelopmentEnvironments",
            "readDirectories", "readEnvironmentLocations", "includeUnknownLocations", "roots", "maxDepth", "maxDirectories");
        if (root.GetProperty("items").ValueKind != JsonValueKind.Array) throw new InvalidDataException("items 必须是数组。");
        foreach (var item in root.GetProperty("items").EnumerateArray())
            Require(item, "name", "version", "category", "publisher", "location", "source", "scope", "evidence", "recoveryStatus");
        var snapshot = root.Deserialize<InventorySnapshot>(Options) ?? throw new InvalidDataException("清单为空。");
        if (snapshot.Options == null || snapshot.Items == null || snapshot.Warnings == null || snapshot.Options.Roots == null
            || snapshot.OperatingSystem == null || snapshot.Coverage == null
            || snapshot.Options.Roots.Any(x => x == null) || snapshot.Warnings.Any(x => x == null)
            || snapshot.Options.MaxDepth < 0 || snapshot.Options.MaxDepth > 12 || snapshot.Options.MaxDirectories < 1)
            throw new InvalidDataException("清单包含缺失或无效字段。");
        foreach (var item in snapshot.Items)
            if (item == null || string.IsNullOrWhiteSpace(item.Name) || item.Version == null || item.Location == null
                || item.Category == null || item.Publisher == null || item.Source == null || item.Scope == null
                || item.Evidence == null || item.RecoveryStatus == null)
                throw new InvalidDataException("软件或环境项目包含无效字段。");
        return snapshot;
    }

    private static void Require(JsonElement element, params string[] names)
    {
        if (element.ValueKind != JsonValueKind.Object) throw new InvalidDataException("清单必须包含有效对象。");
        foreach (var name in names)
            if (!element.TryGetProperty(name, out _)) throw new InvalidDataException($"清单缺少字段：{name}。");
    }

    private static void ValidateUniqueProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw new InvalidDataException($"JSON 含重复字段：{property.Name}。");
                ValidateUniqueProperties(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var child in element.EnumerateArray()) ValidateUniqueProperties(child);
    }
}
