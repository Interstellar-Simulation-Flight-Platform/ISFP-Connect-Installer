using System;
using System.IO;
using System.Text.Json;
using System.Windows.Controls;

namespace ISFPInstaller;

public partial class ChangelogPage : Page
{
    public ChangelogPage()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadChangelog();
    }

    void LoadChangelog()
    {
        try
        {
            // 从嵌入 ZIP 读取安装器的 version.json
            var zipData = InstallPage.ExtractEmbeddedZip(Environment.ProcessPath!);
            if (zipData == null) { VersionText.Text = "未找到版本信息"; return; }

            string? embeddedChangelog = null;
            string? embeddedVersion = null;
            using (var ms = new MemoryStream(zipData))
            using (var archive = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Read))
            {
                var entry = archive.GetEntry("version.json");
                if (entry != null)
                {
                    using var reader = new StreamReader(entry.Open());
                    var json = reader.ReadToEnd();
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;
                    embeddedVersion = root.TryGetProperty("version", out var v) ? v.GetString() : "?";
                    embeddedChangelog = root.TryGetProperty("changelog", out var c) ? c.GetString() : "";
                }
            }

            // 读取已安装版本的 version.json
            string? installedVersion = null;
            var installedPath = Path.Combine(MainWindow.TargetDir, "version.json");
            if (File.Exists(installedPath))
            {
                try
                {
                    var json = File.ReadAllText(installedPath);
                    using var doc = JsonDocument.Parse(json);
                    installedVersion = doc.RootElement.TryGetProperty("version", out var v) ? v.GetString() : "?";
                }
                catch { }
            }

            VersionText.Text = $"{installedVersion ?? "?"}  →  {embeddedVersion ?? "?"}";
            var display = (embeddedChangelog ?? "")
                .Replace("\\n", "\n")               // JSON 转义 → 真实换行
                .Replace("\n", "\n• ")              // 每行加 bullet
                .TrimStart('\n').TrimStart();
            ChangelogText.Text = string.IsNullOrEmpty(display)
                ? "暂无详细的更新日志。"
                : "• " + display;
        }
        catch (Exception ex)
        {
            VersionText.Text = "加载失败";
            ChangelogText.Text = ex.Message;
        }
    }
}
