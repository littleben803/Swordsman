using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class SwordsmanHd4xBuild
{
    public static string BuildIosSimulatorBundle()
    {
        return BuildIosBundle( "ios-simulator" );
    }

    public static string BuildIosDeviceBundle()
    {
        return BuildIosBundle( "ios-device" );
    }

    private static string BuildIosBundle( string variant )
    {
        // Validate the approved inputs and the existing cache before using it for iOS.
        BuildAndValidateApprovedBundle();
        string recipe = GetHdCacheRecipeHash();
        List<HdCacheInput> inputs = CreateHdCacheInputs( recipe );
        var names = new List<string>( inputs.Count );
        var addresses = new List<string>( inputs.Count );
        foreach ( HdCacheInput input in inputs )
        {
            string path = GetHdCacheAssetPath( input.asset.stagingPath );
            if ( !File.Exists( GetAbsoluteProjectPath( path ) ) )
                throw new FileNotFoundException( "Approved HD cache asset is missing.", path );
            names.Add( path );
            addresses.Add( input.asset.stagingPath.ToLowerInvariant() );
        }

        string output = GetAbsoluteProjectPath(
            "Builds/HD4X/static-mvp/unity-bundles/" + variant );
        if ( Directory.Exists( output ) ) Directory.Delete( output, true );
        Directory.CreateDirectory( output );
        AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles( output,
            new[] { new AssetBundleBuild {
                assetBundleName = BundleName,
                assetNames = names.ToArray(),
                addressableNames = addresses.ToArray(),
            } }, BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.iOS );
        string bundlePath = Path.Combine( output, BundleName );
        if ( manifest == null || !File.Exists( bundlePath ) || new FileInfo( bundlePath ).Length == 0 )
            throw new InvalidOperationException( "iOS HD AssetBundle build failed." );
        Debug.LogFormat( "SWORDSMAN_IOS_HD_BUNDLE assets={0} bytes={1} path={2}",
            inputs.Count, new FileInfo( bundlePath ).Length, bundlePath );
        return bundlePath;
    }
}
