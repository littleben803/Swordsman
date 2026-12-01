using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public static class SwordsmanIosBuild
{
    private const string LegacyInputPlugin = "Assets/Plugins/Unity.InputSystem.dll";

    public static void ValidateMobileLandscapeOnly()
    {
        if ( PlayerSettings.defaultInterfaceOrientation != UIOrientation.AutoRotation ||
            PlayerSettings.allowedAutorotateToPortrait ||
            PlayerSettings.allowedAutorotateToPortraitUpsideDown ||
            !PlayerSettings.allowedAutorotateToLandscapeLeft ||
            !PlayerSettings.allowedAutorotateToLandscapeRight )
            throw new InvalidOperationException( "Mobile orientation must allow only both landscape directions." );
        Debug.Log( "SWORDSMAN_MOBILE_ORIENTATION landscape-left=true landscape-right=true portrait=false" );
    }

    public static void ExcludeLegacyInputPluginFromIos()
    {
        PluginImporter importer = AssetImporter.GetAtPath( LegacyInputPlugin ) as PluginImporter;
        if ( importer == null )
            throw new FileNotFoundException( "Legacy input plugin importer is missing.", LegacyInputPlugin );
        if ( !importer.GetCompatibleWithAnyPlatform() || importer.GetCompatibleWithEditor() )
            throw new InvalidOperationException( "Unexpected legacy input plugin compatibility settings." );

        if ( !importer.GetExcludeFromAnyPlatform( BuildTarget.iOS ) )
        {
            importer.SetExcludeFromAnyPlatform( BuildTarget.iOS, true );
            importer.SaveAndReimport();
        }
        if ( !importer.GetExcludeFromAnyPlatform( BuildTarget.iOS ) ||
            importer.GetExcludeFromAnyPlatform( BuildTarget.StandaloneOSX ) )
            throw new InvalidOperationException( "Legacy input plugin platform isolation failed." );
        Debug.Log( "SWORDSMAN_IOS_LEGACY_INPUT excluded=iOS retained=StandaloneOSX" );
    }

    private static readonly string[] Scenes =
    {
        "Assets/Scenes/level0.unity",
        "Assets/Scenes/level1.unity",
        "Assets/Scenes/level2.unity",
        "Assets/Scenes/level3.unity",
    };

    public static void BuildSimulatorChapterTestsAllChapters()
    {
        BuildChapterTestsAllChapters( false );
    }

    public static void BuildDeviceChapterTestsAllChapters()
    {
        SwordsmanSceneValidation.ValidateScenes();
        BuildChapterTestsAllChapters( true );
    }

    private static void BuildChapterTestsAllChapters( bool device )
    {
        ValidateMobileLandscapeOnly();
        PluginImporter importer = AssetImporter.GetAtPath( LegacyInputPlugin ) as PluginImporter;
        if ( importer == null || !importer.GetExcludeFromAnyPlatform( BuildTarget.iOS ) )
            throw new InvalidOperationException( "Exclude the legacy Input System DLL from iOS first." );
        const string fixtureFolder = "Assets/StreamingAssets/SwordsmanChapterTests";
        const string sceneFolder = "Assets/__SwordsmanIosBuildScenes";
        const string fontFolder = "Assets/__SwordsmanIosFontStaging";
        string templateSettingsPath = Path.GetFullPath( Path.Combine( Application.dataPath,
            "../ProjectSettings/SceneTemplateSettings.json" ) );
        byte[] templateSettings = File.Exists( templateSettingsPath ) ? File.ReadAllBytes( templateSettingsPath ) : null;
        if ( Directory.Exists( fixtureFolder ) )
            throw new InvalidOperationException( "Reserved chapter test staging folder already exists." );
        if ( Directory.Exists( sceneFolder ) )
            throw new InvalidOperationException( "Reserved iOS scene staging folder already exists." );
        if ( Directory.Exists( fontFolder ) )
            throw new InvalidOperationException( "Reserved iOS font staging folder already exists." );

        ConfigureIosPlayerTextures();
        RemovePreviousProducts( device );
        string bundlePath = device
            ? SwordsmanHd4xBuild.BuildIosDeviceBundle()
            : SwordsmanHd4xBuild.BuildIosSimulatorBundle();
        try
        {
            SwordsmanHd4xBuild.StageBundleForPlayer( bundlePath );
            Directory.CreateDirectory( fixtureFolder );
            File.Copy( "Assets/ChapterTests/presets.json", fixtureFolder + "/presets.json", false );
            if ( Directory.Exists( "Assets/ChapterTests/Checkpoints" ) )
            {
                foreach ( string file in Directory.GetFiles( "Assets/ChapterTests/Checkpoints", "*", SearchOption.AllDirectories ) )
                {
                    string name = Path.GetFileName( file );
                    if ( name != "BattleStart.dat" && name != "BattleStart.json" ) continue;
                    string target = fixtureFolder + "/Checkpoints" +
                        file.Substring( "Assets/ChapterTests/Checkpoints".Length );
                    Directory.CreateDirectory( Path.GetDirectoryName( target ) );
                    File.Copy( file, target, false );
                }
            }
            string[] stagedScenes = StageIosScenes( sceneFolder );
            StageIosFont( fontFolder );
            AssetDatabase.Refresh( ImportAssetOptions.ForceSynchronousImport );
            BuildIosPlayer( stagedScenes, device );
        }
        finally
        {
            AssetDatabase.DeleteAsset( fontFolder );
            AssetDatabase.DeleteAsset( sceneFolder );
            AssetDatabase.DeleteAsset( fixtureFolder );
            SwordsmanHd4xBuild.RemoveStagedPlayerBundle();
            if ( templateSettings != null ) File.WriteAllBytes( templateSettingsPath, templateSettings );
        }
    }

    [Serializable]
    private class ArtInventory
    {
        public ReferenceMigration referenceMigration;
    }

    [Serializable]
    private class ReferenceMigration
    {
        public string[] excludedMixedAtlases;
    }

    private static void ConfigureIosPlayerTextures()
    {
        var inventory = JsonUtility.FromJson<ArtInventory>( File.ReadAllText( "docs/static-art-mvp-resources.json" ) );
        var exclusions = new HashSet<string>( inventory.referenceMigration.excludedMixedAtlases, StringComparer.OrdinalIgnoreCase );
        if ( exclusions.Count != 48 )
            throw new InvalidOperationException( "Expected 48 protected mixed atlases in the art inventory." );

        var paths = new List<string>();
        foreach ( string root in new[] { "Assets/Texture2D", "Assets/Resources/texture", "Assets/Resources/VirtualKeyboard/Bronze" } )
            paths.AddRange( Directory.GetFiles( root, "*.png", SearchOption.AllDirectories ) );
        paths.Add( "Assets/Resources/StartupPrototype/PortraitStill.png" );

        int changed = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach ( string file in paths )
            {
                string path = file.Replace( Path.DirectorySeparatorChar, '/' );
                if ( exclusions.Contains( path ) ) continue;
                var importer = AssetImporter.GetAtPath( path ) as TextureImporter;
                if ( importer == null ) throw new InvalidOperationException( "Missing texture importer: " + path );
                var ios = importer.GetPlatformTextureSettings( "iPhone" );
                if ( ios.overridden && ios.format == TextureImporterFormat.ASTC_6x6 && ios.compressionQuality == 100 )
                    continue;
                if ( !ios.overridden )
                    ios.maxTextureSize = importer.GetDefaultPlatformTextureSettings().maxTextureSize;
                ios.name = "iPhone";
                ios.overridden = true;
                ios.format = TextureImporterFormat.ASTC_6x6;
                ios.compressionQuality = 100;
                importer.SetPlatformTextureSettings( ios );
                importer.SaveAndReimport();
                changed++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        Debug.LogFormat( "SWORDSMAN_IOS_PLAYER_TEXTURES changed={0} excluded={1}", changed, exclusions.Count );
    }

    private static void StageIosFont( string folder )
    {
        const string source = "Assets/Fonts/NotoSansSC-Regular.ttf";
        TrueTypeFontImporter sourceImporter = AssetImporter.GetAtPath( source ) as TrueTypeFontImporter;
        if ( sourceImporter == null ) throw new FileNotFoundException( "iOS Chinese font is missing.", source );
        if ( !sourceImporter.includeFontData )
        {
            sourceImporter.includeFontData = true;
            sourceImporter.SaveAndReimport();
        }
        AssetDatabase.CreateFolder( "Assets", "__SwordsmanIosFontStaging" );
        AssetDatabase.CreateFolder( folder, "Resources" );
        string target = folder + "/Resources/SwordsmanIosChineseFont.ttf";
        if ( !AssetDatabase.CopyAsset( source, target ) )
            throw new InvalidOperationException( "Could not stage iOS Chinese font." );
        if ( !AssetDatabase.CopyAsset( "Assets/Fonts/NotoSansSC-OFL.txt",
            folder + "/Resources/NotoSansSC-OFL.txt" ) )
            throw new InvalidOperationException( "Could not stage iOS Chinese font license." );
        AssetDatabase.ImportAsset( target, ImportAssetOptions.ForceSynchronousImport );
        TrueTypeFontImporter stagedImporter = AssetImporter.GetAtPath( target ) as TrueTypeFontImporter;
        if ( stagedImporter == null || !stagedImporter.includeFontData || AssetDatabase.LoadAssetAtPath<Font>( target ) == null )
            throw new InvalidOperationException( "Staged iOS Chinese font has no usable font data." );
        Debug.Log( "SWORDSMAN_IOS_FONT_STAGED path=" + target );
    }

    private static string[] StageIosScenes( string folder )
    {
        AssetDatabase.CreateFolder( "Assets", "__SwordsmanIosBuildScenes" );
        string[] staged = new string[ Scenes.Length ];
        for ( int i = 0; i < Scenes.Length; i++ )
        {
            staged[ i ] = folder + "/" + Path.GetFileName( Scenes[ i ] );
            if ( !AssetDatabase.CopyAsset( Scenes[ i ], staged[ i ] ) )
                throw new InvalidOperationException( "Could not stage iOS scene: " + Scenes[ i ] );
            Scene scene = EditorSceneManager.OpenScene( staged[ i ], OpenSceneMode.Single );
            int eventSystems = 0;
            foreach ( GameObject root in scene.GetRootGameObjects() )
            {
                EventSystem system = root.GetComponentInChildren<EventSystem>( true );
                if ( system == null ) continue;
                eventSystems++;
                GameObject host = system.gameObject;
                int removedLegacy = 0;
                foreach ( BaseInputModule module in host.GetComponents<BaseInputModule>() )
                    if ( module != null && module.GetType().FullName == "UnityEngine.InputSystem.UI.InputSystemUIInputModule" )
                    {
                        UnityEngine.Object.DestroyImmediate( module );
                        removedLegacy++;
                    }
                int removedMissing = GameObjectUtility.RemoveMonoBehavioursWithMissingScript( host );
                if ( removedLegacy + removedMissing != 1 )
                    throw new InvalidOperationException( "Unexpected iOS input module count in " + Scenes[ i ] );
                if ( host.GetComponent<StandaloneInputModule>() == null ) host.AddComponent<StandaloneInputModule>();
                system.sendNavigationEvents = false;
                Debug.LogFormat( "SWORDSMAN_IOS_INPUT_SCENE scene={0} legacyRemoved={1} missingRemoved={2} standalone=true",
                    staged[ i ], removedLegacy, removedMissing );
            }
            if ( eventSystems != 1 || !EditorSceneManager.SaveScene( scene ) )
                throw new InvalidOperationException( "Could not save staged iOS input scene: " + staged[ i ] );
        }
        return staged;
    }

    private static string BuildRoot( bool device )
    {
        return Path.GetFullPath( Path.Combine( Application.dataPath,
            device ? "../Builds/iOS/Device" : "../Builds/iOS/Simulator" ) );
    }

    private static void RemovePreviousProducts( bool device )
    {
        string buildRoot = BuildRoot( device );
        string output = Path.Combine( buildRoot, "Swordsman-ChapterTests-AllChapters" );
        string derivedData = Path.Combine( buildRoot, "DerivedData" );
        if ( Directory.Exists( output ) ) Directory.Delete( output, true );
        if ( Directory.Exists( derivedData ) ) Directory.Delete( derivedData, true );
        Debug.Log( "SWORDSMAN_IOS_FRESH_BUILD target=" +
            ( device ? "Device" : "Simulator" ) + " removed previous Xcode project and DerivedData" );
    }

    private static void BuildIosPlayer( string[] stagedScenes, bool device )
    {
        string buildRoot = BuildRoot( device );
        string output = Path.Combine( buildRoot, "Swordsman-ChapterTests-AllChapters" );
        Directory.CreateDirectory( buildRoot );
        string settingsPath = Path.GetFullPath( Path.Combine( Application.dataPath,
            "../ProjectSettings/ProjectSettings.asset" ) );
        byte[] originalSettings = File.ReadAllBytes( settingsPath );
        iOSSdkVersion oldSdk = PlayerSettings.iOS.sdkVersion;
        AppleMobileArchitectureSimulator oldArchitecture = PlayerSettings.iOS.simulatorSdkArchitecture;
        bool oldSplash = PlayerSettings.SplashScreen.show;
        bool oldUnityLogo = PlayerSettings.SplashScreen.showUnityLogo;
        BuildReport report;
        try
        {
            PlayerSettings.iOS.sdkVersion = device ? iOSSdkVersion.DeviceSDK : iOSSdkVersion.SimulatorSDK;
            if ( !device ) PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            if ( PlayerSettings.SplashScreen.show || PlayerSettings.SplashScreen.showUnityLogo )
                throw new InvalidOperationException( "Could not disable the Unity splash screen for iOS." );
            report = BuildPipeline.BuildPlayer( new BuildPlayerOptions {
                scenes = stagedScenes,
                locationPathName = output,
                target = BuildTarget.iOS,
                options = BuildOptions.Development | BuildOptions.CompressWithLz4,
                extraScriptingDefines = device
                    ? new[] { "SWORDSMAN_CHAPTER_TESTS" }
                    : new[] { "SWORDSMAN_CHAPTER_TESTS", "SWORDSMAN_IOS_SIMULATOR" },
            } );
        }
        finally
        {
            PlayerSettings.iOS.sdkVersion = oldSdk;
            PlayerSettings.iOS.simulatorSdkArchitecture = oldArchitecture;
            PlayerSettings.SplashScreen.show = oldSplash;
            PlayerSettings.SplashScreen.showUnityLogo = oldUnityLogo;
            AssetDatabase.SaveAssets();
            File.WriteAllBytes( settingsPath, originalSettings );
        }
        BuildSummary summary = report.summary;
        Debug.LogFormat( "SWORDSMAN_IOS_{0}_BUILD result={1} errors={2} warnings={3} output={4}",
            device ? "DEVICE" : "SIMULATOR", summary.result, summary.totalErrors,
            summary.totalWarnings, summary.outputPath );
        if ( summary.result != BuildResult.Succeeded )
            throw new InvalidOperationException( "iOS Xcode project build failed: " + summary.result );
    }
}
