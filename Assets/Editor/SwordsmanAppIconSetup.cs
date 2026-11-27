using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.iOS;
using UnityEngine;

public static class SwordsmanAppIconSetup
{
    private const string IconPath = "Assets/Icon/SwordsmanAppIcon.png";

    public static void ConfigureAndValidate()
    {
        ConfigureImporter();
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>( IconPath );
        if ( icon == null || icon.width != 1024 || icon.height != 1024 )
            throw new InvalidOperationException( "App icon must be an imported 1024x1024 texture: " + IconPath );

        Configure( NamedBuildTarget.Standalone, icon );
        Configure( NamedBuildTarget.iOS, icon );
        ConfigureIosPlatformIcons( icon );
        AssetDatabase.SaveAssets();
        ValidateOnly();
    }

    private static void ConfigureImporter()
    {
        TextureImporter importer = AssetImporter.GetAtPath( IconPath ) as TextureImporter;
        if ( importer == null ) throw new InvalidOperationException( "App icon importer is missing: " + IconPath );
        if ( !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed
            && importer.maxTextureSize == 1024 ) return;

        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 1024;
        importer.SaveAndReimport();
    }

    public static void ValidateOnly()
    {
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>( IconPath );
        if ( icon == null ) throw new InvalidOperationException( "App icon is not imported: " + IconPath );
        Validate( NamedBuildTarget.Standalone, icon );
        Validate( NamedBuildTarget.iOS, icon );
        ValidateIosPlatformIcons( icon );
    }

    private static void Configure( NamedBuildTarget target, Texture2D icon )
    {
        int[] sizes = PlayerSettings.GetIconSizes( target, IconKind.Application );
        if ( sizes == null || sizes.Length == 0 )
            throw new InvalidOperationException( "No application icon slots for " + target.TargetName );

        Texture2D[] icons = new Texture2D[sizes.Length];
        for ( int i = 0; i < icons.Length; i++ ) icons[i] = icon;
        PlayerSettings.SetIcons( target, icons, IconKind.Application );
        Debug.LogFormat( "SWORDSMAN_APP_ICON configured target={0} slots={1}", target.TargetName, icons.Length );
    }

    private static void Validate( NamedBuildTarget target, Texture2D expected )
    {
        Texture2D[] actual = PlayerSettings.GetIcons( target, IconKind.Application );
        int[] sizes = PlayerSettings.GetIconSizes( target, IconKind.Application );
        if ( actual == null || sizes == null || actual.Length != sizes.Length )
            throw new InvalidOperationException( "Application icon slot count mismatch for " + target.TargetName );
        for ( int i = 0; i < actual.Length; i++ )
        {
            if ( actual[i] != expected )
                throw new InvalidOperationException( "Application icon differs at " + target.TargetName + " slot " + i );
        }
        Debug.LogFormat( "SWORDSMAN_APP_ICON validated target={0} slots={1} asset={2}",
            target.TargetName, actual.Length, IconPath );
    }

    private static void ConfigureIosPlatformIcons( Texture2D icon )
    {
        ConfigureIosIconKind( iOSPlatformIconKind.Application, icon );
        ConfigureIosIconKind( iOSPlatformIconKind.Marketing, icon );
    }

    private static void ConfigureIosIconKind( PlatformIconKind kind, Texture2D icon )
    {
        PlatformIcon[] slots = PlayerSettings.GetPlatformIcons( NamedBuildTarget.iOS, kind );
        if ( slots == null || slots.Length == 0 )
            throw new InvalidOperationException( "No iOS platform icon slots for " + kind );
        foreach ( PlatformIcon slot in slots ) slot.SetTexture( icon, 0 );
        PlayerSettings.SetPlatformIcons( NamedBuildTarget.iOS, kind, slots );
        Debug.LogFormat( "SWORDSMAN_IOS_ICON configured kind={0} slots={1}", kind, slots.Length );
    }

    private static void ValidateIosPlatformIcons( Texture2D expected )
    {
        ValidateIosIconKind( iOSPlatformIconKind.Application, expected );
        ValidateIosIconKind( iOSPlatformIconKind.Marketing, expected );
    }

    private static void ValidateIosIconKind( PlatformIconKind kind, Texture2D expected )
    {
        PlatformIcon[] slots = PlayerSettings.GetPlatformIcons( NamedBuildTarget.iOS, kind );
        if ( slots == null || slots.Length == 0 )
            throw new InvalidOperationException( "No iOS platform icon slots for " + kind );
        foreach ( PlatformIcon slot in slots )
        {
            if ( slot.GetTexture( 0 ) != expected )
                throw new InvalidOperationException( "iOS platform icon differs for " + kind );
        }
        Debug.LogFormat( "SWORDSMAN_IOS_ICON validated kind={0} slots={1}", kind, slots.Length );
    }

}
