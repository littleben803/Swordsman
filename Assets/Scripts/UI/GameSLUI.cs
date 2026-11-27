using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public enum GameSLType
{
    Save = 0,
    Load,

    Count
}

public class GameSLUI : GameUI<GameSLUI>
{
    GameSLUISlot[] slot = new GameSLUISlot[ GameDefine.MAX_SAVE ];

    GameSLType slType;

    Text text;
    Text loading;

    int selection = 0;
    GameAskUI askUI;
    Sprite desktopBackground;

    public int Selection { get { return selection; } }
    public GameSLType Type { get { return slType; } }


    public override void initSingleton()
    {
        Image background = transform.Find( "back" ).GetComponent<Image>();
        if ( Application.isMobilePlatform )
        {
            SwordsmanMobileBackdrop.FillScreen( background );
        }
        else if ( background.sprite != null && background.sprite.name == "camp08_t0" )
        {
            // Desktop keeps the 16:10 viewport and sees the center of the single wide source.
            Sprite source = background.sprite;
            Rect sourceRect = source.rect;
            RectTransform frame = background.rectTransform;
            float cropWidth = Mathf.Min( sourceRect.width,
                Mathf.Round( sourceRect.height * frame.rect.width / frame.rect.height ) );
            Rect crop = new Rect( sourceRect.x + ( sourceRect.width - cropWidth ) * 0.5f,
                sourceRect.y, cropWidth, sourceRect.height );
            desktopBackground = Sprite.Create( source.texture, crop, new Vector2( 0.5f, 0.5f ),
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect );
            desktopBackground.name = source.name;
            background.sprite = desktopBackground;
        }

        for ( int i = 0 ; i < GameDefine.MAX_SAVE ; i++ )
        {
            slot[ i ] = transform.Find( "item" + i ).GetComponent<GameSLUISlot>();
        }

        text = transform.Find( "text" ).GetComponent<Text>();
        loading = transform.Find( "loading" ).GetComponent<Text>();

        askUI = GetComponentInChildren<GameAskUI>();
    }

    void OnDestroy()
    {
        if ( desktopBackground != null ) Destroy( desktopBackground );
    }

    void onLoadGame()
    {
        GameUserData.instance.load( selection  );
    }




    public void onClick()
    {
        if ( IsShowAskUI )
        {
            if ( IsOKAskUI )
            {
                switch ( slType )
                {
                    case GameSLType.Save:
                        {
                            GameUserData.instance.save( selection  );

                            updateData();
                        }
                        break;
                    case GameSLType.Load:
                        {
                            GameBlackUI.instance.showBlack( 0.5f , onLoadGame );
                        }
                        break;
                }
            }
            else
            {
            }

            unShowAskUI();
        }
        else
        {
            switch ( slType )
            {
                case GameSLType.Save:
                        showAskUI( true );
                    break;
                case GameSLType.Load:
                    {
                        if ( GameUserData.instance.SaveInfo[ selection ].Stage != 0 )
                        {
                            showAskUI( true );
                        }
                    }
                    break;
            }

        }
    }

    public void select( int n )
    {
        selection = n;

        if ( selection < 0 )
        {
            selection = 0;
        }

        if ( selection >= GameDefine.MAX_SAVE - 1 )
        {
            selection = GameDefine.MAX_SAVE - 1;
        }

        for ( int i = 0 ; i < GameDefine.MAX_SAVE ; i++ )
        {
            slot[ i ].clear();
        }

        slot[ selection ].select();
    }

    public void updateData()
    {
        for ( int i = 0 ; i < GameDefine.MAX_SAVE ; i++ )
        {
            slot[ i ].setData( GameUserData.instance.SaveInfo[ i ] );
        }
    }

    public void clear()
    {
        for ( int i = 0 ; i < GameDefine.MAX_SAVE ; i++ )
        {
            slot[ i ].clear();
        }
    }

    public void show( GameSLType t )
    {
        slType = t;

        show();

        text.text = GameStringData.instance.getString( GameStringType.SaveTitle + (int)t );
        loading.text = "";

        updateData();
    }

    protected override void onUIFadeIn()
    {
        base.onUIFadeIn();

        select( 0 );
    }

    public void showAskUI( bool b )
    {
        askUI.show( b );

        RectTransform trans = slot[ selection ].GetComponent<RectTransform>();
        askUI.setPos( trans.anchoredPosition.x + 80 , trans.anchoredPosition.y + 11 );
    }

    public void unShowAskUI()
    {
        askUI.unShow();
    }

    public bool IsShowAskUI { get { return askUI.IsShow; } }
    public bool IsOKAskUI { get { return askUI.IsOK; } }
}


