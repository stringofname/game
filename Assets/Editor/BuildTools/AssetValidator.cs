using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AssetValidator
{
    private const long DefaultLargeFileBytes = 50L * 1024L * 1024L;
    private static readonly Regex CjkRegex = new Regex(@"[\u3400-\u4dbf\u4e00-\u9fff\uf900-\ufaff]", RegexOptions.Compiled);
    private static readonly Regex RiskyPathRegex = new Regex(@"[^A-Za-z0-9_\-./]", RegexOptions.Compiled);

    [Serializable]
    public class AssetValidationIssue
    {
        public string severity;
        public string code;
        public string path;
        public string message;
    }

    [Serializable]
    public class AssetValidationReport
    {
        public string generatedAtUtc;
        public int errorCount;
        public int warningCount;
        public List<AssetValidationIssue> issues = new List<AssetValidationIssue>();

        public bool HasErrors
        {
            get { return errorCount > 0; }
        }
    }

    [MenuItem("Tools/Build Tools/Run Asset Validation")]
    public static void RunFromMenu()
    {
        RunValidation(writeReport: true, logToConsole: true);
    }

    public static AssetValidationReport RunValidation(bool writeReport = true, bool logToConsole = true)
    {
        AssetValidationReport report = new AssetValidationReport
        {
            generatedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
        };

        CheckBuildSettingsScenes(report);
        CheckMissingScriptsInPrefabs(report);
        CheckMissingScriptsInScenes(report);
        CheckAssetPathRisks(report);
        CheckLargeFiles(report, DefaultLargeFileBytes);
        CheckResourcesFolders(report);

        report.errorCount = report.issues.Count(issue => issue.severity == "Error");
        report.warningCount = report.issues.Count(issue => issue.severity == "Warning");

        if (writeReport)
        {
            WriteReports(report);
        }

        if (logToConsole)
        {
            LogReport(report);
        }

        return report;
    }

    private static void CheckBuildSettingsScenes(AssetValidationReport report)
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        List<EditorBuildSettingsScene> enabledScenes = scenes
            .Where(scene => scene.enabled && !string.IsNullOrEmpty(scene.path))
            .ToList();

        if (enabledScenes.Count == 0)
        {
            AddIssue(report, "Error", "NO_ENABLED_SCENE", "ProjectSettings/EditorBuildSettings.asset",
                "Build Settings does not contain any enabled scene.");
            return;
        }

        foreach (EditorBuildSettingsScene scene in enabledScenes)
        {
            if (!File.Exists(ToAbsolutePath(scene.path)))
            {
                AddIssue(report, "Error", "MISSING_BUILD_SCENE", scene.path,
                    "Enabled Build Settings scene file does not exist.");
            }
        }
    }

    private static void CheckMissingScriptsInPrefabs(AssetValidationReport report)
    {
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                AddIssue(report, "Warning", "UNLOADABLE_PREFAB", path, "Prefab could not be loaded by AssetDatabase.");
                continue;
            }

            CheckMissingScriptsInGameObjectTree(report, prefab, path);
        }
    }

    private static void CheckMissingScriptsInScenes(AssetValidationReport report)
    {
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");
        foreach (string guid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Scene scene = default;

            try
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    CheckMissingScriptsInGameObjectTree(report, root, path);
                }
            }
            catch (Exception ex)
            {
                AddIssue(report, "Warning", "SCENE_SCAN_FAILED", path, "Scene scan failed: " + ex.Message);
            }
            finally
            {
                if (scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }

    private static void CheckMissingScriptsInGameObjectTree(AssetValidationReport report, GameObject root, string assetPath)
    {
        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        foreach (Transform transform in transforms)
        {
            int missingCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
            if (missingCount <= 0)
            {
                continue;
            }

            AddIssue(report, "Error", "MISSING_SCRIPT", assetPath,
                string.Format("GameObject '{0}' has {1} missing script component(s).",
                    GetHierarchyPath(transform), missingCount));
        }
    }

    private static void CheckAssetPathRisks(AssetValidationReport report)
    {
        foreach (string path in GetAssetsOnlyPaths())
        {
            if (path.Contains(" "))
            {
                AddIssue(report, "Warning", "SPACE_IN_PATH", path, "Asset path contains spaces, which can break CI scripts.");
            }

            if (CjkRegex.IsMatch(path))
            {
                AddIssue(report, "Warning", "CJK_IN_PATH", path, "Asset path contains Chinese/CJK characters.");
            }

            if (RiskyPathRegex.IsMatch(path))
            {
                AddIssue(report, "Warning", "SPECIAL_CHAR_IN_PATH", path,
                    "Asset path contains characters outside letters, numbers, underscore, hyphen, dot, and slash.");
            }
        }
    }

    private static void CheckLargeFiles(AssetValidationReport report, long maxFileBytes)
    {
        string projectRoot = GetProjectRoot();
        foreach (string file in Directory.GetFiles(Application.dataPath, "*", SearchOption.AllDirectories))
        {
            if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            FileInfo info = new FileInfo(file);
            if (info.Length <= maxFileBytes)
            {
                continue;
            }

            string relativePath = ToProjectRelativePath(file, projectRoot);
            AddIssue(report, "Warning", "LARGE_ASSET", relativePath,
                string.Format("Asset is {0:F1} MB, above the {1:F1} MB threshold.",
                    info.Length / 1024f / 1024f, maxFileBytes / 1024f / 1024f));
        }
    }

    private static void CheckResourcesFolders(AssetValidationReport report)
    {
        foreach (string path in GetAssetsOnlyPaths())
        {
            if (path.EndsWith("/Resources", StringComparison.OrdinalIgnoreCase) ||
                path.Contains("/Resources/"))
            {
                AddIssue(report, "Warning", "RESOURCES_FOLDER", path,
                    "Resources folder exists. Keep it small because all Resources assets are included in builds.");
            }
        }
    }

    private static IEnumerable<string> GetAssetsOnlyPaths()
    {
        return AssetDatabase.GetAllAssetPaths()
            .Where(path => path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) || path == "Assets");
    }

    private static void AddIssue(AssetValidationReport report, string severity, string code, string path, string message)
    {
        report.issues.Add(new AssetValidationIssue
        {
            severity = severity,
            code = code,
            path = NormalizePath(path),
            message = message
        });
    }

    private static void WriteReports(AssetValidationReport report)
    {
        string reportDir = Path.Combine(GetProjectRoot(), "BuildReports");
        Directory.CreateDirectory(reportDir);

        string jsonPath = Path.Combine(reportDir, "asset_validation_report.json");
        string markdownPath = Path.Combine(reportDir, "asset_validation_report.md");

        File.WriteAllText(jsonPath, JsonUtility.ToJson(report, true), Encoding.UTF8);
        File.WriteAllText(markdownPath, BuildMarkdownReport(report), Encoding.UTF8);
        AssetDatabase.Refresh();
    }

    private static string BuildMarkdownReport(AssetValidationReport report)
    {
        StringBuilder builder = new StringBuilder();
        builder.AppendLine("# Unity Asset Validation Report");
        builder.AppendLine();
        builder.AppendLine("- Generated UTC: " + report.generatedAtUtc);
        builder.AppendLine("- Errors: " + report.errorCount);
        builder.AppendLine("- Warnings: " + report.warningCount);
        builder.AppendLine();

        if (report.issues.Count == 0)
        {
            builder.AppendLine("No asset validation issues found.");
            return builder.ToString();
        }

        builder.AppendLine("| Severity | Code | Path | Message |");
        builder.AppendLine("| --- | --- | --- | --- |");
        foreach (AssetValidationIssue issue in report.issues)
        {
            builder.AppendLine(string.Format("| {0} | {1} | `{2}` | {3} |",
                issue.severity, issue.code, issue.path, EscapeMarkdownCell(issue.message)));
        }

        return builder.ToString();
    }

    private static void LogReport(AssetValidationReport report)
    {
        Debug.Log(string.Format("Asset validation finished: {0} error(s), {1} warning(s).",
            report.errorCount, report.warningCount));

        foreach (AssetValidationIssue issue in report.issues)
        {
            string line = string.Format("[{0}] {1}: {2} - {3}", issue.severity, issue.code, issue.path, issue.message);
            if (issue.severity == "Error")
            {
                Debug.LogError(line);
            }
            else
            {
                Debug.LogWarning(line);
            }
        }
    }

    private static string GetHierarchyPath(Transform transform)
    {
        List<string> names = new List<string>();
        Transform current = transform;
        while (current != null)
        {
            names.Add(current.name);
            current = current.parent;
        }

        names.Reverse();
        return string.Join("/", names);
    }

    private static string GetProjectRoot()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    }

    private static string ToAbsolutePath(string projectRelativePath)
    {
        return Path.Combine(GetProjectRoot(), projectRelativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    private static string ToProjectRelativePath(string absolutePath, string projectRoot)
    {
        Uri rootUri = new Uri(projectRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar);
        Uri fileUri = new Uri(absolutePath);
        return NormalizePath(Uri.UnescapeDataString(rootUri.MakeRelativeUri(fileUri).ToString()));
    }

    private static string NormalizePath(string path)
    {
        return path.Replace("\\", "/");
    }

    private static string EscapeMarkdownCell(string value)
    {
        return value.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
    }
}
