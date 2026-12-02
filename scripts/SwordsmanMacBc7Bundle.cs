using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Compiled only in the isolated macOS BC7 import project.
public static class SwordsmanMacBc7Bundle
{
    public static void Build()
    {
        var rows = File.ReadAllLines("inventory.tsv").Select(line => line.Split('\t')).ToArray();
        var build = new AssetBundleBuild {
            assetBundleName = "swordsman-hd4x",
            assetNames = rows.Select(row => row[0]).ToArray(),
            addressableNames = rows.Select(row => row[1]).ToArray(),
        };
        Directory.CreateDirectory("macos");
        var manifest = BuildPipeline.BuildAssetBundles("macos", new[] { build },
            BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode,
            BuildTarget.StandaloneOSX);
        if (manifest == null) throw new InvalidOperationException("BC7 Bundle build failed.");
        var bundle = AssetBundle.LoadFromFile(Path.GetFullPath("macos/" + build.assetBundleName));
        if (bundle == null) throw new InvalidOperationException("Cannot open BC7 Bundle.");
        try
        {
            if (bundle.GetAllAssetNames().Length != rows.Length)
                throw new InvalidDataException("Unexpected BC7 asset inventory.");
            foreach (var row in rows)
            {
                var texture = bundle.LoadAsset<Texture2D>(row[1]);
                if (texture == null || texture.format != TextureFormat.BC7 ||
                    texture.width != int.Parse(row[2]) || texture.height != int.Parse(row[3]))
                    throw new InvalidDataException("BC7 format or size mismatch: " + row[1]);
                Resources.UnloadAsset(texture);
            }
            Debug.Log("SWORDSMAN_MAC_BC7_VERIFIED textures=" + rows.Length);
        }
        finally { bundle.Unload(true); }
    }
}
