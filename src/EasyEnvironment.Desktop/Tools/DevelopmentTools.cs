using System.Diagnostics;
using System.IO;
using EasyEnvironment.Desktop.Models;

namespace Peter28.Tools;

public static class DevelopmentTools
{
    private static readonly Dictionary<string, string> Markers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["dotnet.exe"] = ".NET Host", ["python.exe"] = "Python", ["python3.exe"] = "Python",
        ["node.exe"] = "Node.js", ["java.exe"] = "Java Runtime", ["javac.exe"] = "Java JDK",
        ["go.exe"] = "Go", ["rustc.exe"] = "Rust", ["cargo.exe"] = "Cargo",
        ["ruby.exe"] = "Ruby", ["php.exe"] = "PHP", ["gcc.exe"] = "GCC",
        ["clang.exe"] = "LLVM/Clang", ["cl.exe"] = "MSVC", ["cmake.exe"] = "CMake",
        ["git.exe"] = "Git", ["docker.exe"] = "Docker CLI", ["conda.exe"] = "Conda",
        ["adb.exe"] = "Android Platform Tools", ["flutter.bat"] = "Flutter", ["dart.exe"] = "Dart"
    };

    public static bool IsDevelopment(string name) => new[] { ".net", "python", "node.js", "java", "jdk", "sdk", "visual studio", "rust", "golang", "ruby", "php", "cmake", "docker", "anaconda", "miniconda", "android", "llvm", "git" }
        .Any(token => name.Contains(token, StringComparison.OrdinalIgnoreCase));

    public static InventoryItem? FromExecutable(string path, bool includeSoftware)
    {
        var file = Path.GetFileName(path);
        var isDevelopment = Markers.TryGetValue(file, out var name);
        if (!isDevelopment && (!includeSoftware || !file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))) return null;
        if (file.Contains("unins", StringComparison.OrdinalIgnoreCase) || file.Contains("setup", StringComparison.OrdinalIgnoreCase)) return null;
        var info = FileVersionInfo.GetVersionInfo(path);
        return new InventoryItem
        {
            Name = name ?? (string.IsNullOrWhiteSpace(info.ProductName) ? Path.GetFileNameWithoutExtension(path) : info.ProductName),
            Version = string.IsNullOrWhiteSpace(info.ProductVersion) ? "未知（未执行程序）" : info.ProductVersion,
            Publisher = info.CompanyName ?? "", Location = path,
            Category = isDevelopment ? "开发环境" : "软件候选",
            Source = "文件元数据", Evidence = file, Scope = "文件",
            RecoveryStatus = "需人工核实；发现文件不代表可用或独立安装"
        };
    }

    public static IEnumerable<string> KnownRoots(bool environmentLocations)
    {
        foreach (var folder in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
        {
            var root = Environment.GetFolderPath(folder);
            foreach (var name in new[] { "dotnet", "Java", "nodejs", "Go", "Microsoft Visual Studio", "Windows Kits", "LLVM", "CMake", "Git", "Docker" })
                if (!string.IsNullOrWhiteSpace(root)) yield return Path.Combine(root, name);
        }
        if (!environmentLocations) yield break;
        foreach (var name in new[] { "PATH", "DOTNET_ROOT", "JAVA_HOME", "GOPATH", "GOROOT", "CARGO_HOME", "RUSTUP_HOME", "ANDROID_HOME", "ANDROID_SDK_ROOT", "CONDA_PREFIX", "VIRTUAL_ENV" })
            foreach (var path in (Environment.GetEnvironmentVariable(name) ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
                if (Path.IsPathFullyQualified(path.Trim().Trim('"'))) yield return path.Trim().Trim('"');
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (var suffix in new[] { ".cargo/bin", ".rustup/toolchains", "miniconda3", "anaconda3", "AppData/Local/Programs/Python", "AppData/Local/Android/Sdk" })
            yield return Path.Combine(home, suffix);
    }
}
