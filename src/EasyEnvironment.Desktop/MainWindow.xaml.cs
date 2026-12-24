using System.IO;
using System.Windows;
using EasyEnvironment.Desktop.Models;
using EasyEnvironment.Desktop.Services;
using Microsoft.Win32;
using Peter28.Tools;

namespace EasyEnvironment.Desktop;

public partial class MainWindow : Window
{
    private CancellationTokenSource? cancellation;
    private InventorySnapshot? snapshot;

    public MainWindow()
    {
        InitializeComponent();
        Closing += (_, _) => cancellation?.Cancel();
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "选择要扫描的磁盘根目录或软件目录", Multiselect = true };
        if (dialog.ShowDialog(this) == true)
            RootsBox.Text = string.Join(";", RootsBox.Text.Split(';', StringSplitOptions.RemoveEmptyEntries).Concat(dialog.FolderNames).Distinct(StringComparer.OrdinalIgnoreCase));
    }

    private async void Scan_Click(object sender, RoutedEventArgs e)
    {
        if (cancellation != null) return;
        try
        {
            if (ConsentOption.IsChecked != true) throw new InvalidOperationException("请先勾选读取权限授权。");
            if (!int.TryParse(DepthBox.Text, out var depth) || depth < 0 || depth > 12) throw new ArgumentException("深度必须是 0–12 的整数。");
            if (!int.TryParse(LimitBox.Text, out var limit) || limit < 1 || limit > 200000) throw new ArgumentException("目录上限必须为 1–200000。");
            var roots = RootsBox.Text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var root in roots)
            {
                if (!Path.IsPathFullyQualified(root) || !Directory.Exists(root)) throw new ArgumentException($"路径必须是存在的绝对路径：{root}");
                if (ScanPathTools.IsLinked(root)) throw new ArgumentException($"为避免超出授权范围，不接受链接路径：{root}");
            }
            var options = new ScanOptions
            {
                ConsentGranted = true, ReadInstalledSoftware = RegistryOption.IsChecked == true,
                ReadDevelopmentEnvironments = DevelopmentOption.IsChecked == true,
                ReadDirectories = DirectoriesOption.IsChecked == true, ReadEnvironmentLocations = EnvironmentOption.IsChecked == true,
                IncludeUnknownLocations = UnknownOption.IsChecked == true, Roots = roots, MaxDepth = depth, MaxDirectories = limit
            };
            if (!options.ReadInstalledSoftware && !options.ReadDevelopmentEnvironments && !options.ReadDirectories) throw new ArgumentException("至少选择一个扫描来源。");
            if (options.ReadDirectories && roots.Length == 0) throw new ArgumentException("额外 EXE 扫描需要指定磁盘或目录。");
            var scope = roots.Length == 0 ? "未限制磁盘；仅注册表和常见 SDK 目录" : string.Join("\n", roots);
            var message = $"允许本次只读扫描？\n\n范围：{scope}\n软件注册表：{options.ReadInstalledSoftware}\n开发环境目录：{options.ReadDevelopmentEnvironments}\n额外 EXE 扫描：{options.ReadDirectories}\nPATH / 用户工具目录：{options.ReadDevelopmentEnvironments && options.ReadEnvironmentLocations}\n包括未知安装位置：{options.IncludeUnknownLocations}\n深度：{depth}；目录上限：{limit}\n\nSteam 游戏排除。不会提权或运行发现的程序。扫描拒绝访问的项目会记录到结果。";
            if (MessageBox.Show(this, message, "确认本次扫描授权", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            cancellation = new CancellationTokenSource();
            SetBusy(true);
            snapshot = null;
            ResultsGrid.ItemsSource = null;
            WarningsBox.Clear();
            SnapshotInfoBox.Clear();
            StatusText.Text = "正在扫描…";
            var progress = new Progress<string>(value => StatusText.Text = value);
            var token = cancellation.Token;
            snapshot = await Task.Run(() => new InventoryScanner().Scan(options, progress, token), token);
            token.ThrowIfCancellationRequested();
            DisplaySnapshot(snapshot, "本次扫描");
            StatusText.Text = $"完成：{snapshot.Items.Count} 项，{snapshot.Warnings.Count} 条读取限制。可导出本次结果。";
        }
        catch (OperationCanceledException)
        {
            snapshot = null;
            StatusText.Text = "扫描已取消；本次部分结果不导出，请重新扫描。";
        }
        catch (Exception ex)
        {
            StatusText.Text = "未完成扫描。";
            MessageBox.Show(this, ex.Message, "扫描提示", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            cancellation?.Dispose();
            cancellation = null;
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        OptionsPanel.IsEnabled = !busy;
        ScanButton.IsEnabled = !busy;
        ImportButton.IsEnabled = !busy;
        CancelButton.IsEnabled = busy;
        JsonButton.IsEnabled = SnapshotButton.IsEnabled = !busy && snapshot != null;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => cancellation?.Cancel();
    private void Json_Click(object sender, RoutedEventArgs e) => Export(false);
    private void Snapshot_Click(object sender, RoutedEventArgs e) => Export(true);

    private async void Import_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "读取 EasyEnvironment JSON 清单或快照",
            Filter = "清单与快照|*.json;*.eesnapshot|JSON 清单|*.json|EasyEnvironment 快照|*.eesnapshot",
            CheckFileExists = true, Multiselect = false
        };
        if (dialog.ShowDialog(this) != true) return;
        SetBusy(true);
        CancelButton.IsEnabled = false;
        StatusText.Text = "正在读取并校验清单…";
        try
        {
            var loaded = await Task.Run(() => SnapshotReaderTools.Load(dialog.FileName));
            DisplaySnapshot(loaded, dialog.FileName);
            snapshot = loaded;
            // A saved historical permission is not authorization to scan this computer.
            ConsentOption.IsChecked = false;
            StatusText.Text = $"已读取：{Path.GetFileName(dialog.FileName)}；{loaded.Items.Count} 项，{loaded.Warnings.Count} 条记录限制。可重新导出。";
        }
        catch (Exception ex)
        {
            StatusText.Text = "读取失败，原有结果保持不变。";
            MessageBox.Show(this, ex.Message, "读取失败", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { SetBusy(false); }
    }

    private void DisplaySnapshot(InventorySnapshot current, string source)
    {
        ResultsGrid.ItemsSource = current.Items;
        WarningsBox.Text = current.Coverage + "\n\n" + (current.Warnings.Count == 0 ? "没有记录读取错误。仍受原始扫描来源及范围限制。" : string.Join("\n", current.Warnings));
        var options = current.Options;
        SnapshotInfoBox.Text = $"来源：{source}\n创建时间：{current.CreatedAt:yyyy-MM-dd HH:mm:ss zzz}\n原系统：{current.OperatingSystem}\n格式：v{current.SchemaVersion} / {current.Kind}\n\n原扫描范围：{(options.Roots.Length == 0 ? "未限制磁盘" : string.Join("; ", options.Roots))}\n软件注册表：{options.ReadInstalledSoftware}\n开发环境：{options.ReadDevelopmentEnvironments}\nEXE 目录扫描：{options.ReadDirectories}\nPATH / 用户工具目录：{options.ReadEnvironmentLocations}\n未知位置：{options.IncludeUnknownLocations}\n深度：{options.MaxDepth}\n目录上限：{options.MaxDirectories}\n\n这是清单的历史配置，不会自动应用到上方扫描选项。导入不授予本机扫描权限，也不会执行文件或恢复软件。";
    }

    private async void Export(bool archive)
    {
        if (snapshot == null) return;
        var dialog = new SaveFileDialog
        {
            Title = archive ? "保存清单快照（不含软件文件）" : "保存 JSON 清单",
            Filter = archive ? "EasyEnvironment 快照|*.eesnapshot" : "JSON 清单|*.json",
            FileName = $"EasyEnvironment-{snapshot.CreatedAt.ToLocalTime():yyyyMMdd-HHmmss}",
            AddExtension = true, OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) != true) return;
        SetBusy(true);
        CancelButton.IsEnabled = false;
        try
        {
            var current = snapshot;
            await Task.Run(() => SnapshotTools.Save(current, dialog.FileName, archive));
            StatusText.Text = $"已保存：{dialog.FileName}";
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "导出失败", MessageBoxButton.OK, MessageBoxImage.Error); }
        finally { SetBusy(false); }
    }
}
