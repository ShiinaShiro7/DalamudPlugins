using System;
using System.IO;

namespace DeepDungeon.Fsd.Dalamud.GameState;

/// <summary>
/// Seeds bundled detailed-map catalogs (shipped inside the plugin package)
/// into the plugin configuration directory on first run. This build has no
/// catalog service endpoint, so bundled files are the only distribution path.
/// Existing files are never overwritten, keeping newer installs intact.
/// </summary>
internal static class DetailedMapBundledSeeder
{
    private const string CatalogDirectoryName = "DetailedMapCatalogs";

    internal static void Seed(string pluginConfigDirectory, string? pluginInstallDirectory)
    {
        try
        {
            string? root = pluginInstallDirectory;
            if (string.IsNullOrEmpty(root))
            {
                root = Path.GetDirectoryName(
                    typeof(DetailedMapBundledSeeder).Assembly.Location);
            }
            if (string.IsNullOrEmpty(root))
            {
                Service.Log.Warning("[FSD] Detailed-map bundled catalog seed skipped: plugin directory unresolved.");
                return;
            }

            string bundledRoot = Path.Combine(root, CatalogDirectoryName);
            if (!Directory.Exists(bundledRoot))
            {
                Service.Log.Warning($"[FSD] Detailed-map bundled catalog seed skipped: {bundledRoot} missing.");
                return;
            }

            string configRoot = Path.Combine(
                Path.GetFullPath(pluginConfigDirectory), CatalogDirectoryName);

            int copied = 0;
            foreach (string scenarioDir in Directory.GetDirectories(bundledRoot))
            {
                string targetDir = Path.Combine(
                    configRoot, Path.GetFileName(scenarioDir));
                copied += CopyMissing(scenarioDir, targetDir);
            }
            if (copied > 0)
            {
                Service.Log.Info($"[FSD] Seeded {copied} bundled detailed-map catalog files into {configRoot}");
            }
        }
        catch (Exception ex)
        {
            Service.Log.Warning($"[FSD] Detailed-map bundled catalog seed failed: {ex.Message}");
        }
    }

    private static int CopyMissing(string sourceDir, string targetDir)
    {
        Directory.CreateDirectory(targetDir);
        int copied = 0;
        foreach (string file in Directory.GetFiles(sourceDir))
        {
            string dest = Path.Combine(targetDir, Path.GetFileName(file));
            if (!File.Exists(dest))
            {
                File.Copy(file, dest);
                copied++;
            }
        }

        foreach (string subDir in Directory.GetDirectories(sourceDir))
        {
            copied += CopyMissing(subDir, Path.Combine(targetDir, Path.GetFileName(subDir)));
        }
        return copied;
    }
}
