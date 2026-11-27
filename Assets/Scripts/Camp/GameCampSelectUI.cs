using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class GameCampSelectUI : GameUI<GameCampSelectUI>
{
    public const int MAX_SLOT = 7;

    GameAnimation gameAnimation;
    int selection = 0;
    Text[] campText = new Text[ MAX_SLOT ];


    public int Selection { get { return selection; } }

    RectTransform transPos;
#if UNITY_IOS && !UNITY_EDITOR
    RectTransform menuRect;
    Vector2 menuPosition;
#endif

    public override void initSingleton()
    {
#if UNITY_IOS && !UNITY_EDITOR
        menuRect = (RectTransform)transform;
        menuPosition = menuRect.anchoredPosition;
#endif
        for ( int i = 0 ; i < MAX_SLOT ; i++ )
        {
            campText[ i ] = transform.Find( "camp" + i ).GetComponent<Text>();
        }

        transPos = transform.Find( "pos" ).GetComponent<RectTransform>();
        gameAnimation = transPos.GetComponentInChildren<GameAnimation>();
        gameAnimation.UI = true;
    }

#if UNITY_IOS && !UNITY_EDITOR
    void LateUpdate()
    {
        if ( !IsShow ) return;
        Canvas canvas = GetComponentInParent<Canvas>();
        if ( canvas == null || canvas.rootCanvas.scaleFactor <= 0.0f ) return;
        RectTransform parent = menuRect.parent as RectTransform;
        if ( parent == null ) return;
        float safeLeft = Screen.safeArea.xMin + 8.0f * canvas.rootCanvas.scaleFactor;
        Vector2 local;
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if ( RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent, new Vector2( safeLeft, Screen.height * 0.5f ), camera, out local ) )
            menuRect.anchoredPosition = new Vector2( local.x, menuPosition.y );
    }
#endif

    private void Start()
    {
        for ( int i = 0 ; i < MAX_SLOT ; i++ )
        {
            campText[ i ].text = GameStringData.instance.getString( GameStringType.Camp0 + i );
        }
    }


    public void select( int i )
    {
        selection = i;

        if ( selection < 0 )
        {
            selection = MAX_SLOT - 1;
        }

        if ( selection >= MAX_SLOT )
        {
            selection = 0;
        }

        transPos.anchoredPosition = new Vector2( 8.0f , campText[ selection ].GetComponent<RectTransform>().anchoredPosition.y + 6 );
    }

    public override void onUnShow()
    {
        gameAnimation.stopAnimation();
        gameAnimation.clearAnimation();
    }

    public void show( int i )
    {
        show();

        select( i );

        gameAnimation.playAnimation( 1 );
    }


}

