using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class GameCampQuitUI : GameUI<GameCampQuitUI>
{
    GameAskUI askUI;
    Text promptText;
    GameString shortPrompt;


    public override void initSingleton()
    {
        askUI = transform.GetComponentInChildren<GameAskUI>();
        promptText = transform.Find( "text" ).GetComponent<Text>();
        GameLocalization localization = promptText.GetComponent<GameLocalization>();
        if ( localization != null ) localization.enabled = false;
        shortPrompt = new GameString();
        shortPrompt.init( "返回标题界面？" );
    }

    public void showAskUI( bool b )
    {
        bool bs = IsShow;

        promptText.text = shortPrompt.String;

        askUI.show( b );

        show();

        if ( !bs )
            showFade();
    }

    public void unShowAskUI()
    {
        askUI.unShow();

        unShowFade();
    }

    public bool IsShowAskUI { get { return askUI.IsShow; } }
    public bool IsOKAskUI { get { return askUI.IsOK; } }

}

