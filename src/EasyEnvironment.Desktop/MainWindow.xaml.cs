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
            StatusText.Text = "正在扫描…";
            var progress = new Progress<string>(value => StatusText.Text = value);
            var token = cancellation.Token;
            snapshot = await Task.Run(() => new InventoryScanner().Scan(options, progress, token), token);
            token.ThrowIfCancellationRequested();
            ResultsGrid.ItemsSource = snapshot.Items;
            WarningsBox.Text = snapshot.Coverage + "\n\n" + (snapshot.Warnings.Count == 0 ? "没有读取错误。仍受所选来源及扫描范围限制。" : string.Join("\n", snapshot.Warnings));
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
        CancelButton.IsEnabled = busy;
        JsonButton.IsEnabled = SnapshotButton.IsEnabled = !busy && snapshot != null;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => cancellation?.Cancel();
    private void Json_Click(object sender, RoutedEventArgs e) => Export(false);
    private void Snapshot_Click(object sender, RoutedEventArgs e) => Export(true);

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
