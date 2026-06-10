using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildCommand
{
    private const string DefaultProductName = "StarCoreSurvival";

    public static void PerformBuild()
    {
        int exitCode = 0;

        try
        {
            BuildOptions buildOptions = BuildOptions.None;
            Dictionary<string, string> args = ParseCommandLineArgs();

            BuildTarget buildTarget = ResolveBuildTarget(GetArg(args, "buildTarget", "StandaloneWindows64"));
            string version = GetArg(args, "version", "0.1.0");
            string buildNumber = GetArg(args, "buildNumber", "local");
            bool developmentBuild = GetBoolArg(args, "developmentBuild", false);
            string outputPath = ResolveOutputPath(GetArg(args, "outputPath", string.Empty), buildTarget, version, buildNumber);

            if (developmentBuild)
            {
                buildOptions |= BuildOptions.Development;
            }

            Debug.Log(string.Format(
                "BuildCommand started. target={0}, version={1}, buildNumber={2}, development={3}, output={4}",
                buildTarget, version, buildNumber, developmentBuild, outputPath));

            AssetValidator.AssetValidationReport validationReport = AssetValidator.RunValidation(writeReport: true, logToConsole: true);
            if (validationReport.HasErrors)
            {
                Debug.LogError("Build stopped because asset validation reported blocking errors.");
                exitCode = 2;
                return;
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled && File.Exists(ToAbsolutePath(scene.path)))
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("Build stopped because no enabled Build Settings scenes were found.");
                exitCode = 3;
                return;
            }

            ApplyVersionSettings(buildTarget, version, buildNumber);
            string outputDirectory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            BuildTargetGroup targetGroup = BuildPipeline.GetBuildTargetGroup(buildTarget);
            if (EditorUserBuildSettings.activeBuildTarget != buildTarget)
            {
                Debug.Log("Switching active build target to " + buildTarget);
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(targetGroup, buildTarget))
                {
                    Debug.LogError("Failed to switch active build target to " + buildTarget);
                    exitCode = 4;
                    return;
                }
            }

            BuildPlayerOptions playerOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                target = buildTarget,
                locationPathName = outputPath,
                options = buildOptions
            };

            BuildReport buildReport = BuildPipeline.BuildPlayer(playerOptions);
            BuildSummary summary = buildReport.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log(string.Format("Build succeeded: {0} bytes written to {1}", summary.totalSize, outputPath));
                exitCode = 0;
            }
            else
            {
                Debug.LogError(string.Format("Build failed with result {0}. See Editor.log for details.", summary.result));
                exitCode = 5;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("Unhandled build exception: " + ex);
            exitCode = 10;
        }
        finally
        {
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }

    public static void ValidateOnly()
    {
        int exitCode = 0;

        try
        {
            AssetValidator.AssetValidationReport validationReport = AssetValidator.RunValidation(writeReport: true, logToConsole: true);
            exitCode = validationReport.HasErrors ? 2 : 0;
        }
        catch (Exception ex)
        {
            Debug.LogError("Unhandled validation exception: " + ex);
            exitCode = 10;
        }
        finally
        {
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }

    private static Dictionary<string, string> ParseCommandLineArgs()
    {
        Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string[] args = Environment.GetCommandLineArgs();

        for (int index = 0; index < args.Length; index++)
        {
            string current = args[index];
            if (!current.StartsWith("-", StringComparison.Ordinal))
            {
                continue;
            }

            string key = current.TrimStart('-');
            string value = "true";
            if (index + 1 < args.Length && !args[index + 1].StartsWith("-", StringComparison.Ordinal))
            {
                value = args[index + 1];
                index++;
            }

            result[key] = value;
        }

        return result;
    }

    private static BuildTarget ResolveBuildTarget(string rawTarget)
    {
        if (string.Equals(rawTarget, "Windows", StringComparison.OrdinalIgnoreCase))
        {
            return BuildTarget.StandaloneWindows64;
        }

        if (Enum.TryParse(rawTarget, true, out BuildTarget parsedTarget))
        {
            return parsedTarget;
        }

        throw new ArgumentException("Unsupported build target: " + rawTarget);
    }

    private static string ResolveOutputPath(string rawOutputPath, BuildTarget target, string version, string buildNumber)
    {
        string fileName = string.Format("{0}_{1}_{2}{3}", DefaultProductName, version, buildNumber, GetTargetExtension(target));
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        if (string.IsNullOrWhiteSpace(rawOutputPath))
        {
            return Path.Combine(projectRoot, "build", target.ToString(), fileName);
        }

        string normalized = rawOutputPath.Replace("\\", Path.DirectorySeparatorChar.ToString());
        string outputPath = Path.IsPathRooted(normalized) ? normalized : Path.Combine(projectRoot, normalized);

        bool looksLikeDirectory = string.IsNullOrEmpty(Path.GetExtension(outputPath)) ||
            outputPath.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal);

        return looksLikeDirectory ? Path.Combine(outputPath, fileName) : outputPath;
    }

    private static string ToAbsolutePath(string projectRelativePath)
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        return Path.Combine(projectRoot, projectRelativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    private static string GetTargetExtension(BuildTarget target)
    {
        if (target == BuildTarget.StandaloneWindows || target == BuildTarget.StandaloneWindows64)
        {
            return ".exe";
        }

        if (target == BuildTarget.Android)
        {
            return ".apk";
        }

        return string.Empty;
    }

    private static void ApplyVersionSettings(BuildTarget target, string version, string buildNumber)
    {
        PlayerSettings.bundleVersion = version;

        if (target == BuildTarget.Android && int.TryParse(buildNumber, out int androidVersionCode))
        {
            PlayerSettings.Android.bundleVersionCode = androidVersionCode;
        }

        PlayerSettings.productName = DefaultProductName;
    }

    private static string GetArg(Dictionary<string, string> args, string key, string defaultValue)
    {
        return args.TryGetValue(key, out string value) && !string.IsNullOrWhiteSpace(value) ? value : defaultValue;
    }

    private static bool GetBoolArg(Dictionary<string, string> args, string key, bool defaultValue)
    {
        if (!args.TryGetValue(key, out string value))
        {
            return defaultValue;
        }

        return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "1", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase);
    }
}
