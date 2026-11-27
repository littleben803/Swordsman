using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SwordsmanIosChineseFont
{
#if UNITY_IOS && !UNITY_EDITOR
    static Font font;

    public static Font Font
    {
        get
        {
            if ( font != null ) return font;
            font = Resources.Load<Font>( "SwordsmanIosChineseFont" );
            if ( font == null )
            {
                Debug.LogError( "SWORDSMAN_IOS_CHINESE_FONT bundled font is missing" );
                return null;
            }
            const string required = "初章始前历再续战阵重现设定帮助章节测试台关闭";
            foreach ( char character in required )
                if ( !font.HasCharacter( character ) )
                    Debug.LogError( "SWORDSMAN_IOS_CHINESE_FONT missing glyph: " + character );
            font.RequestCharactersInTexture( required, 22 );
            Debug.Log( "SWORDSMAN_IOS_CHINESE_FONT loaded=" + font.name );
            return font;
        }
    }

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.BeforeSceneLoad )]
    static void Register()
    {
        SceneManager.sceneLoaded += ApplyToScene;
    }

    static void ApplyToScene( Scene scene, LoadSceneMode mode )
    {
        Font replacement = Font;
        if ( replacement == null ) return;
        int count = 0;
        foreach ( GameObject root in scene.GetRootGameObjects() )
            foreach ( Text text in root.GetComponentsInChildren<Text>( true ) )
            {
                text.font = replacement;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                count++;
            }
        Debug.LogFormat( "SWORDSMAN_IOS_CHINESE_FONT scene={0} texts={1}", scene.name, count );
    }
#else
    public static Font Font { get { return null; } }
#endif
}
