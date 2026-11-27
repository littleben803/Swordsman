using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class GameImageText : Text
{
    [SerializeField]
    UIVertex uiVertex;

    GameAnimation gameAnimation;

    float speed = 0.0f;
    bool start = false;
    string text1 = "";
    int showIndex = 0;
    bool isOver = false;
    float time = 0.0f;
#if !UNITY_IOS || UNITY_EDITOR
    int line = 0;
#endif

    bool isStopLine = false;
    float playbackRate = 1.0f;

#if UNITY_IOS && !UNITY_EDITOR
    readonly TextGenerator pageGenerator = new TextGenerator();

    static bool IsAsciiLetter( char c )
    {
        return ( c >= 'A' && c <= 'Z' ) || ( c >= 'a' && c <= 'z' );
    }

    bool ExceedsMobilePage( string candidate )
    {
        TextGenerationSettings settings = GetGenerationSettings(
            new Vector2( GetPixelAdjustedRect().size.x, 0.0f ) );
        settings.verticalOverflow = VerticalWrapMode.Overflow;
        float height = pageGenerator.GetPreferredHeight( candidate, settings ) / pixelsPerUnit;
        return pageGenerator.lineCount > 3 ||
            height > rectTransform.rect.height - 8.0f;
    }
#endif

    public bool IsStopLine { get { return isStopLine; } }
    public bool IsOver { get { return isOver; } }

    protected override void Awake()
    {
        base.Awake();

        gameAnimation = GetComponentInChildren<GameAnimation>();
    }

    public void clear()
    {
        text = "";

        gameAnimation.stopAnimation();
        gameAnimation.clearAnimation();
    }

    public void showText( string str, float rate = 1.0f )
    {
        text = "";
        isOver = false;
        start = true;
        text1 = str;
        speed = 0.1f;
        time = 0.0f;
        showIndex = 0;
#if !UNITY_IOS || UNITY_EDITOR
        line = 0;
#endif
        isStopLine = false;
        playbackRate = rate;
    }

    protected override void OnPopulateMesh( VertexHelper toFill )
    {
        base.OnPopulateMesh( toFill );

        if ( toFill.currentVertCount == 0 )
            return;

        toFill.PopulateUIVertex( ref uiVertex , toFill.currentVertCount - 1 );
    }

    void updateText()
    {
        showIndex++;

        if ( showIndex > text1.Length )
        {
            start = false;
            text = text1;
            isOver = true;

            gameAnimation.offsetX = (int)( ( uiVertex.position.x + 20 ) / 2.0f );
            gameAnimation.offsetY = (int)( ( uiVertex.position.y + 20 ) / 2.0f );
            gameAnimation.playAnimation( 27 , 41 );

            return;
        }

#if UNITY_IOS && !UNITY_EDITOR
        if ( showIndex > 1 && ExceedsMobilePage( text1.Substring( 0, showIndex ) ) )
        {
            int visibleLength = showIndex - 1;
            int consumed = text1[ showIndex - 1 ] == '\n' ? showIndex : visibleLength;
            // Keep an English word together when it fits on the next page.
            if ( consumed == visibleLength && visibleLength > 0 &&
                IsAsciiLetter( text1[ visibleLength ] ) &&
                IsAsciiLetter( text1[ visibleLength - 1 ] ) )
            {
                int space = text1.LastIndexOf( ' ', visibleLength - 1 );
                if ( space >= 0 && visibleLength - space <= 32 )
                    visibleLength = consumed = space + 1;
            }
            // A newline at the boundary is represented by the page change.
            text = text1.Substring( 0, visibleLength );
            text1 = text1.Substring( consumed );
            showIndex = 0;
            isStopLine = true;
            gameAnimation.offsetX = (int)( ( uiVertex.position.x + 20 ) / 2.0f );
            gameAnimation.offsetY = (int)( ( uiVertex.position.y + 20 ) / 2.0f );
            gameAnimation.playAnimation( 27, 41 );
            return;
        }

        text = text1.Substring( 0, showIndex );
#else

        if ( showIndex > 20 &&
            uiVertex.position.y < 20 && uiVertex.position.x > 500 )
        {
            line = 4;
            showIndex--;
        }

        text = text1.Substring( 0 , showIndex );

        if ( text[ text.Length - 1 ] == '\n' )
        {
            line++;
        }

        if ( line > 3 )
        {
            isStopLine = true;
            speed = 0.1f;
            text1 = text1.Remove( 0 , showIndex );
            showIndex = 0;
            line = 0;

            gameAnimation.offsetX = (int)( ( uiVertex.position.x + 20 ) / 2.0f );
            gameAnimation.offsetY = (int)( ( uiVertex.position.y + 20 ) / 2.0f );
            gameAnimation.playAnimation( 27 , 41 );
        }
#endif

    }

    public void onClick()
    {
        if ( isStopLine )
        {
            isStopLine = false;
            gameAnimation.stopAnimation();
            gameAnimation.clearAnimation();
            time = 0.0f;
            updateText();
            return;
        }

        speed = 0.0f;
    }

    void Update()
    {
        if ( !start ||
            isStopLine )
        {
            return;
        }

        time += Time.deltaTime * playbackRate;

        if ( time < speed )
        {
            return;
        }

        time = 0.0f;

        updateText();
    }
}
