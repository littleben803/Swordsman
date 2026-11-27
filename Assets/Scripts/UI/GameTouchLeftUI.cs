using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class GameTouchLeftUI : GameUI<GameTouchLeftUI>
{
    public override void initSingleton()
    {
        GameVirtualKeyboardSkin.ApplyLeft( transform );
    }

    public void showUI()
    {
        show();
        showFade();

        transform.localScale = new Vector3( GameSetting.instance.touchScale , GameSetting.instance.touchScale , GameSetting.instance.touchScale );
        GameVirtualKeyboardSkin.ApplyMobileSafeInsets( transform, true, GameSetting.instance.touchScale );
    }

    void LateUpdate()
    {
        if ( IsShow ) GameVirtualKeyboardSkin.ApplyMobileSafeInsets( transform, true, transform.localScale.x );
    }

}

