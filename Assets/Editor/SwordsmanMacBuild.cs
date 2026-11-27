using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class SwordsmanMacBuild
{
    private static readonly string[] Scenes =
    {
        "Assets/Scenes/level0.unity",
        "Assets/Scenes/level1.unity",
        "Assets/Scenes/level2.unity",
        "Assets/Scenes/level3.unity",
    };

    public const string PlayerRelativePath = "Builds/macOS/Swordsman-ChapterTests-AllChapters.app";
    public const string ReleasePlayerRelativePath = "Builds/macOS/Release/Swordsman-Heavens-Fall.app";
    private const string MacWindowTitle = "Swordsman: Heaven’s Fall";
    private const string ReleaseFeedUrl = "https://updates.swordsmen.ai/macOS/direct/appcast.xml";
    private const string SparklePublicKey = "kFj1zHL3UEb15iRpyAr8klylCxoVKr1/p7/UJ44MsYM=";

    public static void BuildDevelopmentPlayerChapterTestsAllChapters()
    {
        if ( Array.IndexOf( Environment.GetCommandLineArgs(), "-swordsman-cache-benchmark" ) >= 0 )
            throw new InvalidOperationException( "Separate benchmark players are retired. Use the canonical AllChapters build without the old benchmark argument." );
        var timer = System.Diagnostics.Stopwatch.StartNew();
        BuildChapterTests();
        Debug.LogFormat( "SWORDSMAN_MAC_BUILD_TOTAL seconds={0:F3}", timer.Elapsed.TotalSeconds );
    }

    public static void BuildReleasePlayer()
    {
        RunProcess( "/bin/zsh", Quote( Path.GetFullPath( "scripts/prepare_macos_firebase.sh" ) ) );
        string bundlePath = SwordsmanHd4xBuild.BuildAndValidateApprovedBundle();
        SwordsmanHd4xBuild.StageBundleForPlayer( bundlePath );
        try
        {
            BuildPlayerInternal( new[] { "SWORDSMAN_FIREBASE_ANALYTICS" }, 2560, 1600, ReleasePlayerRelativePath,
                BuildOptions.CompressWithLz4HC, "Release" );
        }
        finally { SwordsmanHd4xBuild.RemoveStagedPlayerBundle(); }
    }

    static void BuildChapterTests()
    {
        const string fixtureFolder = "Assets/StreamingAssets/SwordsmanChapterTests";
        if ( Directory.Exists( fixtureFolder ) )
            throw new InvalidOperationException( "Reserved chapter test staging folder already exists." );
        string[] buildArgs = Environment.GetCommandLineArgs();
        int reuseIndex = Array.IndexOf( buildArgs, "-swordsman-reuse-hd-bundle-sha256" );
        if ( reuseIndex >= 0 && reuseIndex + 1 >= buildArgs.Length ) throw new InvalidOperationException( "Missing locked bundle SHA256." );
        string bundlePath = reuseIndex < 0 ? SwordsmanHd4xBuild.BuildAndValidateApprovedBundle()
            : SwordsmanHd4xBuild.ValidateExistingApprovedBundle( buildArgs[reuseIndex + 1] );
        SwordsmanHd4xBuild.StageBundleForPlayer( bundlePath );
        try
        {
            Directory.CreateDirectory( fixtureFolder );
            File.Copy( "Assets/ChapterTests/presets.json", fixtureFolder + "/presets.json", false );
            if ( Directory.Exists( "Assets/ChapterTests/Checkpoints" ) )
            {
                foreach ( string file in Directory.GetFiles( "Assets/ChapterTests/Checkpoints", "*", SearchOption.AllDirectories ) )
                {
                    string name = Path.GetFileName( file );
                    if ( name != "BattleStart.dat" && name != "BattleStart.json" ) continue;
                    string target = fixtureFolder + "/Checkpoints" + file.Substring( "Assets/ChapterTests/Checkpoints".Length );
                    Directory.CreateDirectory( Path.GetDirectoryName( target ) ); File.Copy( file, target, false );
                }
            }
            AssetDatabase.Refresh( ImportAssetOptions.ForceSynchronousImport );
            string[] defines = { "SWORDSMAN_CHAPTER_TESTS", "SWORDSMAN_CHAPTER_TESTS_LARGE_WINDOW" };
            BuildPlayerInternal( defines, 2560, 1600, PlayerRelativePath,
                BuildOptions.Development | BuildOptions.AllowDebugging | BuildOptions.CompressWithLz4HC,
                "Development" );
        }
        finally
        {
            AssetDatabase.DeleteAsset( fixtureFolder );
            SwordsmanHd4xBuild.RemoveStagedPlayerBundle();
        }
    }

    static void BuildPlayerInternal( string[] extraDefines, int width, int height,
        string relativePath, BuildOptions buildOptions, string buildKind )
    {
        string outputPath = Path.GetFullPath(
            Path.Combine(Application.dataPath, "../" + relativePath));
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

        var options = new BuildPlayerOptions
        {
            scenes = Scenes,
            locationPathName = outputPath,
            target = BuildTarget.StandaloneOSX,
            options = buildOptions,
        };

        if ( extraDefines != null )
        {
            options.extraScriptingDefines = extraDefines;
        }

        int oldWidth = PlayerSettings.defaultScreenWidth;
        int oldHeight = PlayerSettings.defaultScreenHeight;
        FullScreenMode oldMode = PlayerSettings.fullScreenMode;
        UnityEditor.Build.OSArchitecture oldArchitecture = UnityEditor.OSXStandalone.UserBuildSettings.architecture;
        bool oldSplash = PlayerSettings.SplashScreen.show;
        bool oldUnityLogo = PlayerSettings.SplashScreen.showUnityLogo;
        string settingsPath = Path.GetFullPath( Path.Combine( Application.dataPath, "../ProjectSettings/ProjectSettings.asset" ) );
        byte[] originalSettings = File.ReadAllBytes( settingsPath );

        BuildReport report;
        try
        {
            PlayerSettings.defaultScreenWidth = width;
            PlayerSettings.defaultScreenHeight = height;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            report = BuildPipeline.BuildPlayer(options);
        }
        finally
        {
            PlayerSettings.defaultScreenWidth = oldWidth;
            PlayerSettings.defaultScreenHeight = oldHeight;
            PlayerSettings.fullScreenMode = oldMode;
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = oldArchitecture;
            PlayerSettings.SplashScreen.show = oldSplash;
            PlayerSettings.SplashScreen.showUnityLogo = oldUnityLogo;
            AssetDatabase.SaveAssets();
            File.WriteAllBytes( settingsPath, originalSettings );
        }

        BuildSummary summary = report.summary;
        if (summary.result != BuildResult.Succeeded)
        {
            throw new InvalidOperationException(
                "macOS " + buildKind + " Player build failed: " + summary.result);
        }

        string infoPlist = Path.Combine( outputPath, "Contents/Info.plist" );
        if ( !File.Exists( infoPlist ) ) throw new FileNotFoundException( "macOS Info.plist is missing.", infoPlist );
        RunProcess( "/usr/bin/plutil", "-replace CFBundleName -string " + Quote( MacWindowTitle )
            + " " + Quote( infoPlist ) );
        if ( buildKind == "Release" )
        {
            string releaseVersion = ReleaseArgument( "-swordsman-release-version", "1.0.0", @"^[0-9]+\.[0-9]+\.[0-9]+$" );
            string releaseBuild = ReleaseArgument( "-swordsman-release-build", "1", @"^[1-9][0-9]*$" );
            string[] versionParts = releaseVersion.Split( '.' );
            int major = int.Parse( versionParts[0] );
            int minor = int.Parse( versionParts[1] );
            int patch = int.Parse( versionParts[2] );
            int displayBuild = int.Parse( releaseBuild );
            if ( major < 1 || major > 99 || minor > 99 || patch > 99 || displayBuild > 99 )
                throw new InvalidOperationException( "Release version components and build must fit the Sparkle version encoding (major 1-99, others 0-99)." );
            string internalBuild = (major * 100 + minor) + "." + patch + "." + displayBuild;
            RunProcess( "/usr/bin/plutil", "-replace CFBundleShortVersionString -string " + Quote( releaseVersion ) + " "
                + Quote( infoPlist ) );
            RunProcess( "/usr/bin/plutil", "-replace CFBundleVersion -string " + Quote( internalBuild ) + " "
                + Quote( infoPlist ) );
            RunProcess( "/usr/bin/plutil", "-insert SwordsmanDisplayBuild -string " + Quote( releaseBuild ) + " "
                + Quote( infoPlist ) );
            RunProcess( "/usr/bin/plutil", "-insert SUFeedURL -string " + Quote( ReleaseFeedUrl ) + " " + Quote( infoPlist ) );
            RunProcess( "/usr/bin/plutil", "-insert SUPublicEDKey -string " + Quote( SparklePublicKey ) + " " + Quote( infoPlist ) );
            RunProcess( "/usr/bin/plutil", "-insert SUEnableAutomaticChecks -bool NO " + Quote( infoPlist ) );
            RunProcess( "/usr/bin/plutil", "-insert SUAllowsAutomaticUpdates -bool NO " + Quote( infoPlist ) );
        }
        RunMacBuildPostprocess( outputPath, "share_texture_storage.py", "Logs/TextureStorage/builds" );
        if ( buildKind == "Release" ) StageMacFirebase( outputPath );
        StageMacMenuBar( outputPath, buildKind == "Release" );
        // Sharing rewrites affected blocks with system LZ4. Normalize both final
        // containers through Unity's built-in HC codec, then re-sign.
        RecompressPlayerArchives( outputPath );

        Debug.LogFormat(
            "SWORDSMAN_MAC_BUILD kind={0} result={1} errors={2} warnings={3} size={4} output={5}",
            buildKind,
            summary.result,
            summary.totalErrors,
            summary.totalWarnings,
            summary.totalSize,
            summary.outputPath);

    }

    public static void ValidateLz4HcRecompression()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf( args, "-swordsman-lz4hc-probe-report" );
        if ( index >= 0 && index + 1 >= args.Length ) throw new InvalidOperationException( "Missing HC probe report path." );
        RecompressArchive( Path.GetFullPath( PlayerRelativePath + "/Contents/Resources/Data/data.unity3d" ),
            Path.GetFullPath( index < 0 ? "Logs/Lz4HC/probe.json" : args[index + 1] ), false );
    }

    static void RecompressPlayerArchives( string outputPath )
    {
        string evidence = Path.GetFullPath( "Logs/Lz4HC/builds/" + DateTime.UtcNow.ToString( "yyyyMMddTHHmmssfffffffZ" ) );
        string data = Path.Combine( outputPath, "Contents/Resources/Data" );
        RecompressArchive( Path.Combine( data, "data.unity3d" ), Path.Combine( evidence, "data.unity3d.json" ), true );
        RecompressArchive( Path.Combine( data, "StreamingAssets/SwordsmanHD4X/swordsman-hd4x" ),
            Path.Combine( evidence, "swordsman-hd4x.json" ), true );
        string hdBundle = Path.Combine( data, "StreamingAssets/SwordsmanHD4X/swordsman-hd4x" );
        string lzfse = hdBundle + ".swlzfse";
        string lzfseReport = Path.GetFullPath( "Logs/LZFSE/builds/" + DateTime.UtcNow.ToString( "yyyyMMddTHHmmssfffffffZ" ) + "/container.json" );
        RunProcess( "/usr/bin/python3", "-B " + Quote( Path.GetFullPath( "scripts/validate_lzfse_bundle.py" ) )
            + " --input " + Quote( hdBundle ) + " --output " + Quote( lzfse )
            + " --report " + Quote( lzfseReport ) + " --production" );
        File.Delete( hdBundle );
        File.Move( lzfse, hdBundle );
        RunProcess( "/usr/bin/codesign", "--force --sign - " + Quote( outputPath ) );
        RunProcess( "/usr/bin/codesign", "--verify --deep --strict " + Quote( outputPath ) );
    }

    static string ReleaseArgument( string name, string fallback, string pattern )
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf( args, name );
        if ( index < 0 ) return fallback;
        if ( index + 1 >= args.Length || !System.Text.RegularExpressions.Regex.IsMatch( args[index + 1], pattern ) )
            throw new InvalidOperationException( "Invalid Release argument: " + name );
        return args[index + 1];
    }

    static void StageMacMenuBar( string outputPath, bool release )
    {
        string source = Path.GetFullPath( "Builds/HD4X/static-mvp/work/menu-bar-popover-20261125" );
        string layers = Path.Combine( source, "layers" );
        string resourceRoot = Path.Combine( outputPath, "Contents/Resources/SwordsmanMenuBar" );
        string cardsRoot = Path.Combine( outputPath, "Contents/Resources/cards" );
        string plugins = Path.Combine( outputPath, "Contents/Plugins" );
        string[] shared = { "background-morning.png", "background-noon.png", "background-afternoon.png", "background-night.png",
            "notch-morning.png", "notch-noon.png", "notch-afternoon.png", "notch-night.png", "chapter-frame.png", "sword.png" };
        foreach ( string name in shared )
        {
            string input = Path.Combine( layers, name );
            if ( !File.Exists( input ) ) throw new FileNotFoundException( "macOS menu art is missing.", input );
            Directory.CreateDirectory( resourceRoot );
            File.Copy( input, Path.Combine( resourceRoot, name ), true );
        }
        File.Copy( Path.GetFullPath( "Assets/Icon/SwordsmanAppIcon.png" ),
            Path.Combine( resourceRoot, "app-icon.png" ), true );
        string[] cardIds = { "01-title", "02-camp", "03-battle", "04-journey", "05-morning", "06-night", "07-lunch", "08-afternoon", "09-loading" };
        foreach ( string id in cardIds )
        foreach ( string name in new[] { "character.png", "bubble.png" } )
        {
            string input = Path.Combine( source, "cards", id, name );
            if ( !File.Exists( input ) ) throw new FileNotFoundException( "macOS menu art is missing.", input );
            string destination = Path.Combine( cardsRoot, id );
            Directory.CreateDirectory( destination );
            File.Copy( input, Path.Combine( destination, name ), true );
        }
        Directory.CreateDirectory( plugins );
        string library = Path.Combine( plugins, "libSwordsmanMenuBar.dylib" );
        string sparkleFlags = "";
        string firebaseFlags = "";
        if ( release )
        {
            RunProcess( "/bin/zsh", Quote( Path.GetFullPath( "scripts/prepare_macos_sparkle.sh" ) ) );
            string sourceFramework = Path.GetFullPath( "Builds/Tools/Sparkle/2.10.1/Sparkle.framework" );
            string targetFramework = Path.Combine( outputPath, "Contents/Frameworks/Sparkle.framework" );
            if ( Directory.Exists( targetFramework ) ) Directory.Delete( targetFramework, true );
            RunProcess( "/usr/bin/ditto", Quote( sourceFramework ) + " " + Quote( targetFramework ) );
            RunProcess( "/usr/bin/python3", Quote( Path.GetFullPath( "scripts/customize_macos_sparkle_strings.py" ) )
                + " " + Quote( targetFramework ) );
            RunProcess( "/usr/bin/codesign", "--force --sign - " + Quote( targetFramework ) );
            sparkleFlags = " -DSWORDSMAN_RELEASE_UPDATER -F" + Quote( Path.GetDirectoryName( sourceFramework ) )
                + " -framework Sparkle -Wl,-rpath,@loader_path/../Frameworks";
            firebaseFlags = " -DSWORDSMAN_FIREBASE_ANALYTICS -L" + Quote( plugins )
                + " -lSwordsmanFirebaseAnalytics -Wl,-rpath,@loader_path";
        }
        RunProcess( "/usr/bin/xcrun", "clang++ -dynamiclib -fobjc-arc -std=c++17 -arch arm64 -arch x86_64 -mmacosx-version-min=12.0 -framework AppKit -framework QuartzCore"
            + sparkleFlags + firebaseFlags + " -install_name @rpath/libSwordsmanMenuBar.dylib -o "
            + Quote( library ) + " " + Quote( Path.GetFullPath( "scripts/macos_menu_bar.mm" ) ) );
        RunProcess( "/usr/bin/codesign", "--force --sign - " + Quote( library ) );
    }

    static void StageMacFirebase( string outputPath )
    {
        string sourceRoot = Path.GetFullPath( "Builds/Tools/Firebase" );
        string sourceLibrary = Path.Combine( sourceRoot, "libSwordsmanFirebaseAnalytics.dylib" );
        string sourceConfig = Path.Combine( sourceRoot, "GoogleService-Info.plist" );
        string sourceResources = Path.Combine( sourceRoot, "resource-bundles" );
        if ( !File.Exists( sourceLibrary ) || !File.Exists( sourceConfig ) )
            throw new FileNotFoundException( "Prepared Firebase Analytics files are missing." );
        if ( !Directory.Exists( sourceResources ) )
            throw new DirectoryNotFoundException( "Firebase Analytics resource bundles are missing." );
        string plugins = Path.Combine( outputPath, "Contents/Plugins" );
        string resources = Path.Combine( outputPath, "Contents/Resources" );
        Directory.CreateDirectory( plugins );
        Directory.CreateDirectory( resources );
        string library = Path.Combine( plugins, "libSwordsmanFirebaseAnalytics.dylib" );
        File.Copy( sourceLibrary, library, true );
        File.Copy( sourceConfig, Path.Combine( resources, "GoogleService-Info.plist" ), true );
        string[] resourceBundles = Directory.GetDirectories( sourceResources, "*.bundle", SearchOption.TopDirectoryOnly );
        if ( resourceBundles.Length == 0 ) throw new FileNotFoundException( "Firebase Analytics resource bundles are missing." );
        foreach ( string bundle in resourceBundles )
        {
            string destination = Path.Combine( resources, Path.GetFileName( bundle ) );
            if ( Directory.Exists( destination ) ) Directory.Delete( destination, true );
            RunProcess( "/usr/bin/ditto", Quote( bundle ) + " " + Quote( destination ) );
        }
        RunProcess( "/usr/bin/codesign", "--force --sign - " + Quote( library ) );
    }

    static void RecompressArchive( string input, string report, bool replace )
    {
        string output = input + ".lz4hc-tmp";
        if ( File.Exists( output ) ) throw new InvalidOperationException( "Unfinished HC output exists: " + output );
        var timer = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            // Use the matching Editor's native HC codec through a bounded stdio worker.
            var start = new System.Diagnostics.ProcessStartInfo( "/usr/bin/python3",
                "-B " + Quote( Path.GetFullPath( "scripts/recompress_unityfs.py" ) )
                + " --input " + Quote( input ) + " --output " + Quote( output ) + " --report " + Quote( report )
                + " --unity-native-hc" + ( replace ? " --replace" : "" ) )
            {
                UseShellExecute = false, RedirectStandardInput = true,
                RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true,
            };
            using ( var process = System.Diagnostics.Process.Start( start ) )
            {
                var errors = process.StandardError.ReadToEndAsync();
                var worker = System.Threading.Tasks.Task.Run( () =>
                {
                    using ( var reader = new BinaryReader( process.StandardOutput.BaseStream ) )
                    using ( var writer = new BinaryWriter( process.StandardInput.BaseStream ) )
                    {
                        while ( true )
                        {
                            int length = reader.ReadInt32();
                            if ( length == 0 ) break;
                            if ( length < 0 || length > 16 * 1024 * 1024 ) throw new InvalidOperationException( "Invalid HC request length." );
                            byte[] raw = reader.ReadBytes( length );
                            if ( raw.Length != length ) throw new EndOfStreamException( "Truncated HC request." );
                            byte[] packed = new byte[length + length / 255 + 32];
                            int size = CompressHc( raw, packed, raw.Length, packed.Length, 12 );
                            if ( size <= 0 ) throw new InvalidOperationException( "Unity native HC encoding failed." );
                            writer.Write( size ); writer.Write( packed, 0, size ); writer.Flush();
                        }
                    }
                } );
                try
                {
                    if ( !worker.Wait( 720000 ) || !process.WaitForExit( 720000 ) )
                        throw new TimeoutException( "HC verification worker timed out." );
                    Debug.Log( errors.GetAwaiter().GetResult() );
                    if ( process.ExitCode != 0 ) throw new InvalidOperationException( "HC verification failed; archive was not approved." );
                }
                finally { if ( !process.HasExited ) process.Kill(); }
            }
            Debug.LogFormat( "SWORDSMAN_LZ4HC archive={0} seconds={1:F3} report={2}", input, timer.Elapsed.TotalSeconds, report );
        }
        finally { if ( File.Exists( output ) ) File.Delete( output ); }
    }

    [System.Runtime.InteropServices.DllImport( "__Internal", EntryPoint = "LZ4_compress_HC" )]
    static extern int CompressHc( byte[] source, byte[] destination, int sourceSize, int capacity, int level );

    static string Quote( string value )
    {
        return "\"" + value.Replace( "\\", "\\\\" ).Replace( "\"", "\\\"" ) + "\"";
    }

    static void RunProcess( string executable, string arguments )
    {
        var start = new System.Diagnostics.ProcessStartInfo( executable, arguments )
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true,
        };
        using ( var process = System.Diagnostics.Process.Start( start ) )
        {
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            if ( !process.WaitForExit( 720000 ) ) { process.Kill(); throw new TimeoutException( executable ); }
            Debug.Log( stdout.GetAwaiter().GetResult() );
            if ( process.ExitCode != 0 ) throw new InvalidOperationException( stderr.GetAwaiter().GetResult() );
        }
    }

    static void RunMacBuildPostprocess( string outputPath, string script, string evidence )
    {
        string root = Path.GetFullPath( Path.Combine( Application.dataPath, ".." ) );
        Func<string, string> quote = value => "\"" + value.Replace( "\\", "\\\\" ).Replace( "\"", "\\\"" ) + "\"";
        var start = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "/usr/bin/python3",
            Arguments = quote( Path.Combine( root, "scripts/" + script ) )
                + " --app " + quote( outputPath )
                + " --evidence " + quote( Path.Combine( root, evidence ) ),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        using ( var process = System.Diagnostics.Process.Start( start ) )
        {
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            if ( !process.WaitForExit( 720000 ) )
            {
                process.Kill();
                throw new InvalidOperationException( "macOS build postprocessing timed out (" + script + "); do not distribute this build." );
            }
            Debug.Log( stdout.GetAwaiter().GetResult() );
            if ( process.ExitCode != 0 )
                throw new InvalidOperationException( "macOS build postprocessing failed (" + script + "); do not distribute this build. "
                    + stderr.GetAwaiter().GetResult() );
        }
    }
}
