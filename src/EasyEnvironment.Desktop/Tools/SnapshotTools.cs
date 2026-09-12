using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using EasyEnvironment.Desktop.Models;

namespace Peter28.Tools;

public static class SnapshotTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static void Save(InventorySnapshot snapshot, string destination, bool archive)
    {
        var fullPath = Path.GetFullPath(destination);
        var temporary = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var json = JsonSerializer.SerializeToUtf8Bytes(snapshot, JsonOptions);
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                if (!archive) stream.Write(json);
                else
                {
                    using var zip = new ZipArchive(stream, ZipArchiveMode.Create, true);
                    using (var entry = zip.CreateEntry("manifest.json").Open()) entry.Write(json);
                    using (var entry = zip.CreateEntry("checksums.json").Open())
                        JsonSerializer.Serialize(entry, new Dictionary<string, string> { ["manifest.json"] = Convert.ToHexString(SHA256.HashData(json)) }, JsonOptions);
                    using var note = new StreamWriter(zip.CreateEntry("README.txt").Open());
                    note.Write("EasyEnvironment 清单快照 v1。仅含扫描范围、软件/环境元数据与扫描警告；不含安装包、软件文件、密码或恢复执行功能。SHA-256 仅校验完整性。扫描路径可能包含用户名，请检查后再分享。");
                }
            }
            File.Move(temporary, fullPath, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
