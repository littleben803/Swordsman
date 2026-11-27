using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class GameRPGSceneMovement : Singleton<GameRPGSceneMovement>
{
    [SerializeField]
    int posX;
    [SerializeField]
    int posY;

    [SerializeField]
    float posXReal;
    [SerializeField]
    float posYReal;

    int moveToX;
    int moveToY;

    int moveToXReal;
    int moveToYReal;

    int posXSpeed;
    int posYSpeed;

    bool isMoving = false;

    Transform trans;
    GameObject obj;

    OnEventOver onEventOver;


    public int PosX { get { return posX; } }
    public int PosY { get { return posY; } }

    public float PosXReal { get { return posXReal; } }
    public float PosYReal { get { return posYReal; } }

    public override void initSingleton()
    {
        obj = GameObject.Find( "RPGScene" );
        trans = GameObject.Find( "MainCamera" ).transform;
    }

    public void updatePosition()
    {
        if ( posXReal < 0 )
        {
            posXReal = 0;
        }

        if ( posXReal > ( GameRPGManager.instance.Width ) * GameDefine.TEXTURE_WIDTH - GameCameraManager.instance.sceneWidth )
        {
            posXReal = ( GameRPGManager.instance.Width ) * GameDefine.TEXTURE_WIDTH - GameCameraManager.instance.sceneWidth;
        }

        if ( posYReal > 0 )
        {
            posYReal = 0;
        }

        if ( posYReal < -( GameRPGManager.instance.Height ) * GameDefine.TEXTURE_HEIGHT + GameCameraManager.instance.sceneHeight )
        {
            posYReal = -( GameRPGManager.instance.Height ) * GameDefine.TEXTURE_HEIGHT + GameCameraManager.instance.sceneHeight;
        }

        trans.position = new Vector3( posXReal + GameCameraManager.instance.sceneWidthHalf ,
   posYReal - GameCameraManager.instance.sceneHeightHalf + GameRPGManager.instance.LayerHeight ,
   -10.0f );

    }
    
    public void followPos( float x , float y )
    {
        Vector2 xy = new Vector2( x , -y );
        Rect rect = GameDefine.getRPGSceneRect( posXReal , posYReal );

        posXReal = x - GameCameraManager.instance.sceneWidthHalf + GameCameraManager.instance.xOffset;
        posYReal = y + GameCameraManager.instance.sceneHeightHalf;

        if ( rect.Contains( xy ) ||
            !GameRPGManager.instance.checkPosition( x , y ) )
        {

        }
        else
        {
//             if ( xy.x < rect.xMin )
//             {
//                 posXReal = x;
//             }
//             else if ( xy.x > rect.xMax )
//             {
//                 posXReal = GameDefine.getRPGSceneXMax( xy.x );
//             }
// 
//             if ( xy.y < rect.yMin )
//             {
//                 posYReal = GameDefine.getRPGSceneYMin( xy.y );
//             }
//             else if ( xy.y > rect.yMax )
//             {
//                 posYReal = GameDefine.getRPGSceneYMax( xy.y );
//             }
// 
//             posX = (int)( posXReal / GameDefine.TEXTURE_WIDTH );
//             posY = (int)( -posYReal / GameDefine.TEXTURE_HEIGHT );

        }

        updatePosition();

    }

    public void moveTo( int x , int y )
    {
        posX = x;
        posY = y;

        posXReal = posX * GameDefine.TEXTURE_WIDTH;
        posYReal = -posY * GameDefine.TEXTURE_HEIGHT;

        posXReal -= (int)GameCameraManager.instance.xOffset;

        updatePosition();
    }


    public void moveTo( int x , int y , int sx , int sy , OnEventOver over )
    {
        moveToX = x;
        moveToY = y;

        moveToXReal = moveToX * GameDefine.TEXTURE_WIDTH;
        moveToYReal = -moveToY * GameDefine.TEXTURE_HEIGHT;

        moveToXReal -= (int)GameCameraManager.instance.xOffset;

        posXSpeed = GameDefine.getSpeed( sx ) + 10;
        posYSpeed = GameDefine.getSpeed( sy ) + 10;

        isMoving = true;

        onEventOver = over;
    }

//     public void updatePos()
//     {
//         posX = (int)( ( posXReal - GameCameraManager.instance.sceneWidthHlaf ) / GameDefine.TEXTURE_WIDTH );
//         posY = (int)( ( posYReal + GameCameraManager.instance.sceneHeightHlaf ) / GameDefine.TEXTURE_HEIGHT );
// 
//         posXReal -= GameCameraManager.instance.sceneWidthHlaf;
//         posYReal += GameCameraManager.instance.sceneHeightHlaf;
//     }

    public void moveToEvent( int x , int y , int sx , int sy , OnEventOver over )
    {
        moveToX = x;
        moveToY = y;

        moveToXReal = moveToX * GameDefine.TEXTURE_WIDTH;
        moveToYReal = -moveToY * GameDefine.TEXTURE_HEIGHT;

        moveToXReal -= (int)GameCameraManager.instance.xOffset;

        posXSpeed = GameDefine.getSpeed( sx ) + 10;
        posYSpeed = GameDefine.getSpeed( sy ) + 10;

        isMoving = true;

        onEventOver = over;
    }

    void Update()
    {
        float remainingTime = Time.deltaTime;
        int completedMoves = 0;
        while ( isMoving && completedMoves < 16 )
        {
            // The camera stops at the map edge even when an event target lies beyond it.
            float maxX = GameRPGManager.instance.Width * GameDefine.TEXTURE_WIDTH - GameCameraManager.instance.sceneWidth;
            float minY = -GameRPGManager.instance.Height * GameDefine.TEXTURE_HEIGHT + GameCameraManager.instance.sceneHeight;
            float targetX = Mathf.Min( Mathf.Max( moveToXReal, 0.0f ), maxX );
            float targetY = Mathf.Max( Mathf.Min( moveToYReal, 0.0f ), minY );
            float xTime = posXSpeed > 0 ? Mathf.Abs( targetX - posXReal ) / posXSpeed : 0.0f;
            float yTime = posYSpeed > 0 ? Mathf.Abs( targetY - posYReal ) / posYSpeed : 0.0f;
            float usedTime = Mathf.Min( remainingTime, Mathf.Max( xTime, yTime ) );
            if ( usedTime > 0.0f )
            {
                posXReal = Mathf.MoveTowards( posXReal, targetX, posXSpeed * usedTime );
                posYReal = Mathf.MoveTowards( posYReal, targetY, posYSpeed * usedTime );
                if ( usedTime + 0.000001f >= xTime ) posXReal = targetX;
                if ( usedTime + 0.000001f >= yTime ) posYReal = targetY;
                remainingTime -= usedTime;
                updatePosition();
            }

            if ( posXReal != targetX || posYReal != targetY ) break;

            posX = moveToX;
            posY = moveToY;
            isMoving = false;
            completedMoves++;
            if ( onEventOver != null ) onEventOver();
            if ( remainingTime <= 0.0f ) break;
        }
    }



}

