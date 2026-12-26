using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DungeonSurvivor.EditorTools
{
    /// <summary>
    /// 安全的命令行正式 Release 构建入口（Windows x86_64）。
    /// 绝不对外部目录执行无保护的递归删除；若目标目录已存在且非空，自动创建带时间戳的新独立目录。
    /// </summary>
    public static class BuildWindowsRelease
    {
        public static void Build()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string requestedDir = GetArg("-buildOutputDir");
            string outDir = string.IsNullOrWhiteSpace(requestedDir)
                ? Path.Combine(projectRoot, "Builds", "DungeonSurvivor-Windows")
                : Path.GetFullPath(requestedDir);

            ValidateSafeOutputPath(outDir, projectRoot);

            // 若目录已存在且非空，不删除原有文件，自动切换为新的带时间戳独立目录
            if (Directory.Exists(outDir) && Directory.EnumerateFileSystemEntries(outDir).Any())
            {
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                outDir = outDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + "_" + stamp;
                Debug.Log($"[BuildWindowsRelease] Target directory is non-empty; using isolated directory: {outDir}");
            }

            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "DungeonSurvivor.exe");

            // 严格关闭所有开发与调试选项
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.connectProfiler = false;
            EditorUserBuildSettings.buildScriptsOnly = false;

            PlayerSettings.productName = "Dungeon Survivor";

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();
            if (scenes.Length == 0)
                scenes = new[] { "Assets/Scenes/SampleScene.unity" };

            Debug.Log($"[BuildWindowsRelease] Output={exePath}");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            });

            var sum = report.summary;
            Debug.Log($"[BuildWindowsRelease] Result={sum.result}, TotalSize={sum.totalSize}, Time={sum.totalTime}, Errors={sum.totalErrors}, Warnings={sum.totalWarnings}");
            if (sum.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        private static void ValidateSafeOutputPath(string fullPath, string projectRoot)
        {
            string norm = NormalizeDir(fullPath);
            string root = NormalizeDir(Path.GetPathRoot(norm));
            if (string.Equals(norm, root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Refusing to build directly into drive root: {fullPath}");

            string[] forbiddenExact =
            {
                NormalizeDir(projectRoot),
                NormalizeDir(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
                NormalizeDir(Environment.GetFolderPath(Environment.SpecialFolder.Desktop)),
                NormalizeDir(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)),
                NormalizeDir(Environment.GetFolderPath(Environment.SpecialFolder.Windows)),
                NormalizeDir(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles))
            };

            foreach (var bad in forbiddenExact)
            {
                if (!string.IsNullOrEmpty(bad) && string.Equals(norm, bad, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"Refusing to build into protected directory: {fullPath}");
            }

            string[] forbiddenProjectSubtrees =
            {
                NormalizeDir(Path.Combine(projectRoot, "Assets")),
                NormalizeDir(Path.Combine(projectRoot, "ProjectSettings")),
                NormalizeDir(Path.Combine(projectRoot, "Packages")),
                NormalizeDir(Path.Combine(projectRoot, "Library"))
            };

            foreach (var sub in forbiddenProjectSubtrees)
            {
                if (string.Equals(norm, sub, StringComparison.OrdinalIgnoreCase) ||
                    norm.StartsWith(sub + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Refusing to build inside Unity project directory: {fullPath}");
                }
            }
        }

        private static string NormalizeDir(string p)
        {
            if (string.IsNullOrWhiteSpace(p)) return string.Empty;
            return Path.GetFullPath(p).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private static string GetArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                    return args[i + 1];
            }
            return null;
        }
    }
}
