using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class SwordsmanWindowsBuild
{
    const string Output = "Builds/Windows/Swordsman-ChapterTests-AllChapters/Swordsman.exe";
    const string Fixtures = "Assets/StreamingAssets/SwordsmanChapterTests";

    public static void BuildDevelopmentPlayerChapterTestsAllChapters()
    {
        const BuildTarget target = BuildTarget.StandaloneWindows64;
        if (EditorUserBuildSettings.activeBuildTarget != target ||
            !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target) ||
            PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != ScriptingImplementation.Mono2x)
            throw new InvalidOperationException("Launch Unity with -buildTarget Win64 and Windows Mono support.");
        if (Directory.Exists(Fixtures) || Directory.Exists("Assets/StreamingAssets/SwordsmanHD4X"))
            throw new InvalidOperationException("Reserved Windows build staging directories must be absent.");

        SwordsmanSceneValidation.ValidateScenes();
        string bundle = SwordsmanHd4xBuild.BuildWindowsBundle();
        try
        {
            SwordsmanHd4xBuild.StageBundleForPlayer(bundle);
            Directory.CreateDirectory(Fixtures);
            File.Copy("Assets/ChapterTests/presets.json", Path.Combine(Fixtures, "presets.json"));
            const string checkpoints = "Assets/ChapterTests/Checkpoints";
            foreach (string file in Directory.GetFiles(checkpoints, "BattleStart.dat", SearchOption.AllDirectories))
            {
                string relative = file.Substring(checkpoints.Length + 1);
                string destination = Path.Combine(Fixtures, "Checkpoints", relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(file, destination);
                File.Copy(Path.ChangeExtension(file, ".json"), Path.ChangeExtension(destination, ".json"));
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                target = target, locationPathName = Output,
                scenes = new[] { "Assets/Scenes/level0.unity", "Assets/Scenes/level1.unity",
                    "Assets/Scenes/level2.unity", "Assets/Scenes/level3.unity" },
                extraScriptingDefines = new[] { "SWORDSMAN_CHAPTER_TESTS", "SWORDSMAN_CHAPTER_TESTS_LARGE_WINDOW" },
                options = BuildOptions.Development | BuildOptions.AllowDebugging | BuildOptions.CompressWithLz4HC
            });
            var result = report.summary;
            Debug.Log($"SWORDSMAN_WINDOWS_BUILD target={result.platform} result={result.result} errors={result.totalErrors} warnings={result.totalWarnings} bytes={result.totalSize}");
            if (result.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows Player build failed.");
        }
        finally
        {
            if (Directory.Exists(Fixtures))
            {
                if (AssetDatabase.IsValidFolder(Fixtures)) AssetDatabase.DeleteAsset(Fixtures);
                else Directory.Delete(Fixtures, true);
            }
            SwordsmanHd4xBuild.RemoveStagedPlayerBundle();
        }
    }
}
