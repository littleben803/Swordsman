using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class SwordsmanHd4xBuild
{
    public static string BuildWindowsBundle()
    {
        const string output = "Builds/HD4X/static-mvp/unity-bundles/windows-x64";
        if (Directory.Exists(StagingFolder))
            throw new InvalidOperationException("Legacy HD staging folder is present.");

        string recipe = GetHdCacheRecipeHash();
        var state = ReadHdCacheState();
        if (state == null || state.version != HdCacheVersion ||
            state.unityVersion != Application.unityVersion || state.recipeHash != recipe)
            throw new InvalidOperationException("Approved HD importer cache is missing or out of date.");

        var inputs = CreateHdCacheInputs(recipe);
        var cached = state.entries.ToDictionary(entry => entry.path, StringComparer.Ordinal);
        if (cached.Count != inputs.Count)
            throw new InvalidOperationException("HD cache inventory differs from the approved input list.");
        var names = new string[inputs.Count];
        var addresses = new string[inputs.Count];
        for (int i = 0; i < inputs.Count; i++)
        {
            var asset = inputs[i].asset;
            string path = GetHdCacheAssetPath(asset.stagingPath);
            // Dependency hashes in the shared cache were recorded for macOS. Verify
            // the approved pixels and exact imported Sprite configuration on disk.
            if (!cached.TryGetValue(asset.stagingPath, out var entry) ||
                entry.imageHash != asset.approvedSha256 || GetSha256(path) != entry.imageHash ||
                GetSha256(path + ".meta") != entry.metaHash)
                throw new InvalidOperationException("HD cache content differs: " + path);
            names[i] = path;
            addresses[i] = asset.stagingPath.ToLowerInvariant();
        }

        Directory.CreateDirectory(output);
        var build = new AssetBundleBuild { assetBundleName = BundleName, assetNames = names, addressableNames = addresses };
        var manifest = BuildPipeline.BuildAssetBundles(output, new[] { build },
            BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode,
            BuildTarget.StandaloneWindows64);
        string bundle = Path.Combine(output, BundleName);
        if (manifest == null || !File.Exists(bundle))
            throw new InvalidOperationException("Windows HD AssetBundle build failed.");
        ValidateBuiltBundle(bundle);
        Debug.Log($"SWORDSMAN_WINDOWS_HD target=StandaloneWindows64 assets={inputs.Count} sha256={GetSha256(bundle)}");
        return bundle;
    }
}
