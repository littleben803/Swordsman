using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class GameBattleTitleUI : GameUI<GameBattleTitleUI>
{
    OnEventOver onEventOver;
    float time;
    float timeAll;

    Image image;
    Image black;
    Sprite displaySprite;
    bool isShowBlack;
    bool alphaAdd = false;
    float alpha = 0.0f;

    public override void initSingleton()
    {
        image = transform.Find( "Image").GetComponent<Image>();
        black = transform.Find( "Black" ).GetComponent<Image>();
    }

    public void showTitle( int t , OnEventOver over )
    {
        show();

        string resourcePath = "Texture/Map/Stage" + GameDefine.getString2( t ) +
            "/Tanm_" + GameDefine.getString2( t ) + "_t0";
        image.sprite = SwordsmanHd4xSpriteResolver.LoadResource( resourcePath );
        image.sprite = SwordsmanHd4xSpriteResolver.Resolve( image.sprite, resourcePath );
        if ( displaySprite != null )
        {
            Destroy( displaySprite );
            displaySprite = null;
        }
        Sprite source = image.sprite;
        if ( source != null && source.rect.width >= 1744f && source.rect.height >= 804f )
        {
            // The old atlas Image is offset (96,-28). The Black image is 640x400,
            // but its 320x200 viewport ancestor has a 2x transform scale. Using
            // Black's size here doubles the art and crops its title text.
            RectTransform viewport = transform.parent.parent as RectTransform;
            RectTransform art = image.rectTransform;
            float height = viewport.rect.height;
            float width = Application.isMobilePlatform && Screen.height > 0
                ? height * Screen.width / Screen.height : viewport.rect.width;
            art.anchoredPosition = Vector2.zero;
            art.SetSizeWithCurrentAnchors( RectTransform.Axis.Horizontal, width );
            art.SetSizeWithCurrentAnchors( RectTransform.Axis.Vertical, height );
            image.preserveAspect = false;
            // One wide atlas contains the complete mobile image at its top-left.
            // The desktop 16:10 viewport reads only its central portion.
            Rect visible = new Rect( source.rect.x, source.rect.yMax - 804f, 1744f, 804f );
            if ( !Application.isMobilePlatform )
            {
                float cropWidth = Mathf.Round( visible.height * art.rect.width /
                    art.rect.height );
                visible.x += ( visible.width - cropWidth ) * 0.5f;
                visible.width = cropWidth;
            }
            displaySprite = Sprite.Create( source.texture, visible, new Vector2( 0.5f, 0.5f ),
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect );
            image.sprite = displaySprite;
        }

        timeAll = 0.5f;
        time = 0.0f;

        black.color = new Color( 0.0f , 0.0f , 0.0f , 0.0f );
        image.color = new Color( 1.0f , 1.0f , 1.0f , 0.0f );

        alpha = 0.0f;

        isShowBlack = true;
        alphaAdd = true;

        onEventOver = over;
    }

    void OnDestroy()
    {
        if ( displaySprite != null ) Destroy( displaySprite );
    }

    IEnumerator onShowOver( float t )
    {
        yield return new WaitForSeconds( t );

        timeAll = 0.3f;
        time = 0.0f;

        alpha = 1.0f;

        isShowBlack = true;
        alphaAdd = false;
    }

    protected override void onUpdate()
    {
        if ( !isShowBlack )
        {
            return;
        }

        time += Time.deltaTime;

        if ( time > timeAll )
        {
            isShowBlack = false;

            if ( alphaAdd )
            {
                image.color = Color.white;
                black.color = Color.black;

                StartCoroutine( onShowOver( 3.0f ) );
            }
            else
            {
                image.color = new Color( 1.0f , 1.0f , 1.0f , 0.0f );
                black.color = new Color( 0.0f , 0.0f , 0.0f , 0.0f );
                image.sprite = null;

                unShow();

#if UNITY_EDITOR
                Debug.Log( "onEventOver" );
#endif

                if ( onEventOver != null )
                {
                    onEventOver();
                }
            }
        }
        else
        {
            if ( alphaAdd )
            {
                alpha = 1.0f / timeAll * time;
            }
            else
            {
                alpha = 1.0f - 1.0f / timeAll * time;
            }

            //            Debug.Log( "alpha " + alpha + " " + time );
            image.color = new Color( 1.0f , 1.0f , 1.0f , alpha );
            black.color = new Color( 0.0f , 0.0f , 0.0f , alpha );
        }
    }

}

