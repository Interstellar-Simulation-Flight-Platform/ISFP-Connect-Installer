using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ISFPInstaller;

/// <summary>
/// 把组件设置中选择的路径直接合并写入当前用户的客户端 settings.json，
/// 客户端启动时按原有逻辑读取，不再依赖 data/config.ini。
/// </summary>
public static class ClientSettingsWriter
{
    public static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ISFP-Connect", "settings.json");

    /// <summary>写入 X-Plane 与 CSL 路径；空值不覆盖已有设置。</summary>
    public static void Write(string? xplanePath, string? cslPath)
    {
        var xplane = (xplanePath ?? "").Trim();
        var csl = (cslPath ?? "").Trim();
        if (xplane.Length == 0 && csl.Length == 0) return;

        try
        {
            var path = SettingsPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            JsonObject root;
            if (File.Exists(path))
            {
                try
                {
                    root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? new JsonObject();
                }
                catch
                {
                    root = new JsonObject();
                }
            }
            else
            {
                root = new JsonObject();
            }

            if (xplane.Length > 0) root["SimulatorPath"] = xplane;
            if (csl.Length > 0) root["CslPath"] = csl;

            File.WriteAllText(path, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // 写入失败不阻断安装
        }
    }
}
