using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if UNITY_EDITOR || (SWORDSMAN_CHAPTER_TESTS && DEVELOPMENT_BUILD)
// Shared Editor/Player checks. No game-save writes; every touched preference is restored by the caller.
public static class SwordsmanDialogueVerification
{
    public sealed class Preferences
    {
        readonly Dictionary<string, object> values = new Dictionary<string, object>();
        readonly float timeScale = Time.timeScale;
        public Preferences()
        {
            foreach ( string key in new[] { "fastDialogue", "gameSpeedIndex", "virtualKeyboardEnabled", "touchScale", "mode", "location", "enableMusic", "enableSound", "quality" } )
                values[key] = !PlayerPrefs.HasKey( key ) ? null : key == "touchScale" ? (object)PlayerPrefs.GetFloat( key ) : PlayerPrefs.GetInt( key );
        }
        public void Restore()
        {
            foreach ( var pair in values )
                if ( pair.Value == null ) PlayerPrefs.DeleteKey( pair.Key );
                else if ( pair.Value is float ) PlayerPrefs.SetFloat( pair.Key, (float)pair.Value );
                else PlayerPrefs.SetInt( pair.Key, (int)pair.Value );
            PlayerPrefs.Save(); GameSetting.instance.load(); Time.timeScale = timeScale;
        }
    }
    static T Field<T>( object target, string name )
    {
        return (T)target.GetType().GetField( name, BindingFlags.Instance | BindingFlags.NonPublic ).GetValue( target );
    }
    static PointerEventData Pointer( Transform node )
    {
        return new PointerEventData( EventSystem.current ) { pointerId = -1,
            position = RectTransformUtility.WorldToScreenPoint( null, node.position ) };
    }
    static GameImageText ActiveText()
    {
        return Field<GameMsgBoxTextUI>( GameMsgBoxUI.instance, "active" ).GetComponentInChildren<GameImageText>();
    }
#if UNITY_IOS && !UNITY_EDITOR
    static bool IsAsciiLetter( char c )
    {
        return ( c >= 'A' && c <= 'Z' ) || ( c >= 'a' && c <= 'z' );
    }

    static bool InsideSafeArea( RectTransform rect )
    {
        Canvas canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector3[] corners = new Vector3[4]; rect.GetWorldCorners( corners );
        Rect safe = Screen.safeArea;
        foreach ( Vector3 corner in corners )
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint( camera, corner );
            if ( point.x < safe.xMin - 1f || point.x > safe.xMax + 1f ||
                point.y < safe.yMin - 1f || point.y > safe.yMax + 1f ) return false;
        }
        return true;
    }
#endif
    static IEnumerator Typing( bool story, bool fast, Action<float> measured )
    {
        GameSetting.instance.fastDialogue = fast;
        if ( story ) GameMsgBoxUI.instance.showDialogue( -1, 0, 0, "人物对话速度检查甲乙丙丁戊己庚辛壬癸", null );
        else GameMsgBoxUI.instance.showText( -1, 0, 0, "人物对话速度检查甲乙丙丁戊己庚辛壬癸", null );
        var text = ActiveText(); float start = Time.realtimeSinceStartup;
        while ( text.text.Length < 12 ) yield return null;
        measured( Time.realtimeSinceStartup - start );
    }
    public static IEnumerator Run( Action<bool, string> check, Action<string> capture, Func<int, IEnumerator> load )
    {
        float deadline = Time.realtimeSinceStartup + 30;
        while ( GameTitleUI.instance == null || !GameTitleUI.instance.IsShow || GameTitleUI.instance.IsFadeIn )
        {
            if ( GameMovieManager.instance != null && GameMovieManager.instance.IsPlaying ) GameMovieManager.instance.stopMovie();
            if ( Time.realtimeSinceStartup > deadline ) throw new Exception( "Title timeout" );
            yield return null;
        }
#if UNITY_IOS && !UNITY_EDITOR
        var narrativeControls = UnityEngine.Object.FindFirstObjectByType<SwordsmanMobileNarrativeControls>();
        check( narrativeControls != null, "mobile narrative controls installed" );
        int movieCallbacks = 0;
        GameMovieManager.instance.playMovieCenter( "Movie/Title", () => movieCallbacks++ );
        yield return null;
        yield return null;
        var skipMovie = narrativeControls.transform.Find( "NarrativeSkipCanvas/SkipMovie" ).GetComponent<Button>();
        check( skipMovie.gameObject.activeSelf && InsideSafeArea( skipMovie.GetComponent<RectTransform>() ),
            "movie skip button visible inside iOS safe area" );
        skipMovie.onClick.Invoke();
        check( !GameMovieManager.instance.IsPlaying && movieCallbacks == 1,
            "movie skip preserves completion callback" );
#endif
        PlayerPrefs.DeleteKey( "fastDialogue" ); GameSetting.instance.load();
        check( !GameSetting.instance.fastDialogue && GameSetting.instance.DialogueSpeedMultiplier == 1f, "old preferences default to normal dialogue" );
        PlayerPrefs.DeleteKey( "gameSpeedIndex" ); GameSetting.instance.load();
        check( GameSetting.instance.gameSpeedIndex == 0 && GameSetting.instance.GameSpeedMultiplier == 1f,
            "old preferences default to normal game speed" );
        var help = GameHelpUI.instance;
        help.show(); GameSetting.instance.virtualKeyboardEnabled = true; GameTouchCenterUI.instance.showUI();
        yield return new WaitForSecondsRealtime( 0.7f );
#if UNITY_IOS && !UNITY_EDITOR
        check( InsideSafeArea( GameTouchLeftUI.instance.GetComponentInChildren<ETCDPad>().GetComponent<RectTransform>() ) &&
            InsideSafeArea( (RectTransform)GameTouchRightUI.instance.transform.Find( "ButtonA" ) ) &&
            InsideSafeArea( (RectTransform)GameTouchRightUI.instance.transform.Find( "ButtonB" ) ),
            "both virtual control hit areas stay inside iOS safe area " + Screen.safeArea );
        capture( "ios-keyboard-safe-area" );
#endif
        check( help.transform.Find( "dialogue" ) != null && help.transform.Find( "dialogueValue" ).GetComponent<Text>().text == "正常", "single dialogue row defaults to normal" );
        float previous = float.MaxValue;
        foreach ( string name in new[] { "setting0", "dialogue", "gameSpeed", "setting1", "keyboard", "setting2" } )
        {
            float y = ((RectTransform)help.transform.Find( name )).anchoredPosition.y;
            check( previous - y >= 14, "settings row order and spacing " + name ); previous = y;
        }
        foreach ( bool traditional in new[] { false, true } )
        {
            GameSetting.instance.location = traditional ? GameSetting.GameLocation.TraditionalChinese : GameSetting.GameLocation.SimplifiedChinese;
            help.updateSettingText(); Canvas.ForceUpdateCanvases();
            var label = help.transform.Find( "dialogue/text" ).GetComponent<Text>();
            check( label.text == ( traditional ? "對話速度" : "对话速度" ) && label.preferredWidth <= label.rectTransform.rect.width,
                "dialogue label fits " + traditional );
            var gameLabel = help.transform.Find( "gameSpeed/text" ).GetComponent<Text>();
            check( gameLabel.text == ( traditional ? "遊戲速度" : "游戏速度" ) && gameLabel.preferredWidth <= gameLabel.rectTransform.rect.width,
                "game speed label fits " + traditional );
            capture( traditional ? "settings-traditional" : "settings-simplified" );
            yield return new WaitForSecondsRealtime( 0.2f );
        }
        var value = help.transform.Find( "dialogueValue" );
        var pointer = Pointer( value ); var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll( pointer, hits );
        check( hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>( hits[0].gameObject ) == value.gameObject,
            "dialogue value receives mouse clicks (top=" + ( hits.Count > 0 ? hits[0].gameObject.name : "none" ) + ")" );
        ExecuteEvents.Execute( value.gameObject, pointer, ExecuteEvents.pointerClickHandler );
        check( GameSetting.instance.fastDialogue && value.GetComponent<Text>().text == "快速", "mouse click switches to fast" );
        var gameValue = help.transform.Find( "gameSpeedValue" );
        var gamePointer = Pointer( gameValue ); hits.Clear(); EventSystem.current.RaycastAll( gamePointer, hits );
        check( hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>( hits[0].gameObject ) == gameValue.gameObject,
            "game speed value receives mouse clicks" );
        ExecuteEvents.Execute( gameValue.gameObject, gamePointer, ExecuteEvents.pointerClickHandler );
        check( GameSetting.instance.gameSpeedIndex == 1 && Mathf.Approximately( Time.timeScale, 1.25f ),
            "mouse click applies 1.25x game speed" );
        help.onGameSpeed(); help.onGameSpeed(); help.onGameSpeed();
        GameSetting.instance.load(); check( GameSetting.instance.fastDialogue, "fast dialogue preference reloads" );
        help.select( GameHelpUI.DialogueSelection );
        var confirm = GameTouchRightUI.instance.transform.Find( "ButtonA" );
        var confirmPointer = Pointer( confirm );
        ExecuteEvents.Execute( confirm.gameObject, confirmPointer, ExecuteEvents.pointerDownHandler );
        for ( int i = 0; i < 5; i++ ) yield return null;
        ExecuteEvents.Execute( confirm.gameObject, confirmPointer, ExecuteEvents.pointerUpHandler );
        check( !GameSetting.instance.fastDialogue && help.Selection == GameHelpUI.DialogueSelection, "virtual Ent uses selected dialogue toggle" );
        help.activateSelection(); check( GameSetting.instance.fastDialogue, "shared confirm route toggles dialogue" );
        help.select( GameHelpUI.GameSpeedSelection );
        foreach ( float speed in new[] { 1.25f, 1.5f, 2f, 1f } )
        {
            help.activateSelection();
            check( Mathf.Approximately( GameSetting.instance.GameSpeedMultiplier, speed ) &&
                Mathf.Approximately( Time.timeScale, speed ), "game speed selection applies " + speed );
        }
        GameSetting.instance.load();
        check( GameSetting.instance.gameSpeedIndex == 0, "game speed preference reloads" );
        GameSetting.instance.virtualKeyboardEnabled = false; help.updateSettingText();
        help.select( GameHelpUI.ShrinkSelection ); check( help.Selection == GameHelpUI.CloseSelection, "navigation skips disabled size controls after new row" );
        help.unShow(); GameTouchCenterUI.instance.showUI();

        GameUserData.instance.init(); GameUserData.instance.setStage( 1 );
        yield return load( 1 );
        GameSceneManager.instance.SceneType = GameSceneType.Rpg;
        GameRPGInput.instance.enabled = false; GameBlackUI.instance.unShow();
#if UNITY_IOS && !UNITY_EDITOR
        const string longPage = "A longer English localization sentence must remain readable across every page of this dialogue box. " +
            "The next sentence adds enough words to wrap repeatedly while keeping each character in order. " +
            "最后一段中文也必须完整显示，不能沉到屏幕底边以下。";
        GameMsgBoxUI.instance.showDialogue( 5, 0, 0, longPage, null );
        var mobileText = ActiveText(); var assembled = new System.Text.StringBuilder(); int mobilePages = 0;
        mobileText.onClick();
        float pageDeadline = Time.realtimeSinceStartup + 20f;
        while ( !mobileText.IsOver )
        {
            if ( Time.realtimeSinceStartup > pageDeadline ) throw new Exception( "Mobile dialogue pagination timeout" );
            if ( mobileText.IsStopLine )
            {
                check( mobileText.preferredHeight <= mobileText.rectTransform.rect.height - 8f,
                    "mobile dialogue page stays inside visible height" );
                int nextIndex = assembled.Length + mobileText.text.Length;
                check( nextIndex >= longPage.Length || !(
                    mobileText.text.Length > 0 &&
                    IsAsciiLetter( mobileText.text[ mobileText.text.Length - 1 ] ) &&
                    IsAsciiLetter( longPage[ nextIndex ] ) ), "mobile dialogue keeps English words together" );
                assembled.Append( mobileText.text ); mobilePages++;
                if ( mobilePages == 1 )
                {
                    capture( "ios-dialogue-first-page" );
                    yield return new WaitForEndOfFrame();
                }
                mobileText.onClick();
            }
            yield return null;
        }
        check( mobileText.preferredHeight <= mobileText.rectTransform.rect.height - 8f,
            "final mobile dialogue page stays inside visible height" );
        assembled.Append( mobileText.text );
        string joined = assembled.ToString(); int mismatch = 0;
        while ( mismatch < joined.Length && mismatch < longPage.Length && joined[mismatch] == longPage[mismatch] ) mismatch++;
        check( mobilePages >= 2 && joined == longPage,
            "long mixed-language dialogue pages=" + mobilePages + " actual=" + joined.Length +
            " expected=" + longPage.Length + " firstMismatch=" + mismatch +
            " actualTail=" + joined.Substring( Mathf.Max( 0, mismatch - 8 ), Mathf.Min( 24, joined.Length - Mathf.Max( 0, mismatch - 8 ) ) ) +
            " expectedTail=" + longPage.Substring( Mathf.Max( 0, mismatch - 8 ), Mathf.Min( 24, longPage.Length - Mathf.Max( 0, mismatch - 8 ) ) ) );
        GameMsgBoxUI.instance.unShow();

        GameMsgBoxUI.instance.showDialogue( 5, 0, 0, longPage, null );
        mobileText = ActiveText(); mobileText.onClick();
        pageDeadline = Time.realtimeSinceStartup + 10f;
        while ( !mobileText.IsStopLine )
        {
            if ( Time.realtimeSinceStartup > pageDeadline ) throw new Exception( "Automatic page break timeout" );
            yield return null;
        }
        float pageStarted = Time.realtimeSinceStartup;
        while ( mobileText.IsStopLine ) yield return null;
        check( Time.realtimeSinceStartup - pageStarted < 0.7f && mobileText.text.Length > 0,
            "automatic iOS page continuation begins without a long pause" );
        GameMsgBoxUI.instance.unShow();

        GameMsgBoxUI.instance.showDialogue( 5, 0, 0, "一\n二\n三\n四\n五\n六", null );
        mobileText = ActiveText(); assembled.Length = 0; mobilePages = 0;
        mobileText.onClick(); pageDeadline = Time.realtimeSinceStartup + 10f;
        while ( !mobileText.IsOver )
        {
            if ( Time.realtimeSinceStartup > pageDeadline ) throw new Exception( "Explicit newline pagination timeout" );
            if ( mobileText.IsStopLine )
            {
                check( mobileText.preferredHeight <= mobileText.rectTransform.rect.height - 8f,
                    "explicit newline page stays inside visible height" );
                assembled.Append( mobileText.text ); mobilePages++;
                mobileText.onClick();
            }
            yield return null;
        }
        check( mobileText.preferredHeight <= mobileText.rectTransform.rect.height - 8f,
            "final explicit newline page stays inside visible height" );
        assembled.Append( mobileText.text );
        check( mobilePages >= 1 && assembled.ToString().Replace( "\n", "" ) == "一二三四五六",
            "explicit newline dialogue retains every visible character" );
        GameMsgBoxUI.instance.unShow();
#endif
        GameSetting.instance.fastDialogue = false;
        GameMsgBoxUI.instance.showDialogue( -1, 0, 0, "一\n二\n三\n四\n五\n六", null );
        var sharedPageText = ActiveText();
        sharedPageText.onClick();
        float sharedDeadline = Time.realtimeSinceStartup + 10f;
        while ( !sharedPageText.IsStopLine )
        {
            if ( Time.realtimeSinceStartup > sharedDeadline ) throw new Exception( "Shared page continuation timeout" );
            yield return null;
        }
        float sharedPageStarted = Time.realtimeSinceStartup;
        while ( sharedPageText.IsStopLine ) yield return null;
        float sharedPageDelay = Time.realtimeSinceStartup - sharedPageStarted;
        check( sharedPageDelay < 0.7f && sharedPageText.text.Length > 0,
            "all-platform page continuation begins promptly duration=" + sharedPageDelay.ToString( "F2" ) );
        GameMsgBoxUI.instance.unShow();
        float normal = 0, fast = 0, ordinary = 0;
        yield return Typing( true, false, t => normal = t );
        check( Field<float>( GameMsgBoxUI.instance, "playbackRate" ) == 1f && Field<float>( ActiveText(), "playbackRate" ) == 1f, "normal story uses original timing" );
        yield return Typing( true, true, t => fast = t );
        check( Field<float>( GameMsgBoxUI.instance, "playbackRate" ) == 1.5f && Field<float>( ActiveText(), "playbackRate" ) == 1.5f, "fast story explicitly uses 1.5 rate" );
        check( normal / fast > 1.25f && normal / fast < 1.9f, "measured story typing ratio " + ( normal / fast ).ToString( "F2" ) );
        yield return Typing( false, true, t => ordinary = t );
        check( Field<float>( GameMsgBoxUI.instance, "playbackRate" ) == 1f && Field<float>( ActiveText(), "playbackRate" ) == 1f,
            "ordinary and experience message path stays at normal rate" );
        check( ordinary / normal > 0.8f && ordinary / normal < 1.2f, "ordinary typing unchanged with fast setting" );
        foreach ( bool fastMode in new[] { false, true } )
        {
            GameSetting.instance.fastDialogue = fastMode;
            bool done = false;
            GameMsgBoxUI.instance.showDialogue( -1, 0, 0, "甲", () => done = true );
            ActiveText().onClick();
            while ( !ActiveText().IsOver ) yield return null;
            float start = Time.realtimeSinceStartup;
            while ( !done ) yield return null;
            float duration = Time.realtimeSinceStartup - start;
            check( Mathf.Abs( duration - ( fastMode ? 5f / 1.5f : 5f ) ) < 0.2f, "measured auto advance " + fastMode + " duration=" + duration.ToString( "F2" ) );
        }
        GameSetting.instance.fastDialogue = true;
        GameMsgBoxUI.instance.showDialogue( -1, 0, 0, "一\n二\n三\n四\n五", null );
        while ( !ActiveText().IsStopLine ) yield return null;
        GameMsgBoxUI.instance.onClick();
        check( !ActiveText().IsStopLine && Field<float>( ActiveText(), "playbackRate" ) == 1.5f, "manual page continuation retains fast dialogue rate" );
        GameMsgBoxUI.instance.showText( -1, 0, 0, "普通提示", null );
        check( !ActiveText().IsStopLine && Field<float>( ActiveText(), "playbackRate" ) == 1f, "new ordinary message clears stale page state and rate" );
        GameMsgBoxUI.instance.unShow();

        yield return load( 3 );
        GameSceneManager.instance.SceneType = GameSceneType.Battle;
        GameBattleInput.instance.enabled = false; GameBlackUI.instance.unShow();
        var toast = GameBattleGetItemUI.instance;
        foreach ( bool fastMode in new[] { false, true } )
        {
            GameSetting.instance.fastDialogue = fastMode;
            int callbacks = 0; float start = Time.realtimeSinceStartup;
            toast.show( -1, 100, () => callbacks++ );
            while ( !toast.IsFadeOut ) yield return null;
            float visible = Time.realtimeSinceStartup - start;
            check( Mathf.Abs( visible - 1.2f ) < 0.15f, "reward toast holds 1.2 seconds independent of dialogue " + fastMode );
            var fade = toast.GetComponent<GameUIFade>();
            check( Mathf.Approximately( fade.FadeOutTime, 0.3f ), "reward toast retains authored 0.3 second fade" );
            while ( toast.gameObject.activeSelf ) yield return null;
            check( callbacks == 1 && Mathf.Abs( Time.realtimeSinceStartup - start - 1.5f ) < 0.2f, "toast fade finishes once at 1.5 seconds " + fastMode );
        }
        for ( int i = 0; i < 3; i++ ) GameSetting.instance.cycleGameSpeed();
        float fastStart = Time.realtimeSinceStartup;
        toast.show( -1, 100, null );
        while ( toast.gameObject.activeSelf ) yield return null;
        check( Mathf.Abs( Time.realtimeSinceStartup - fastStart - 0.75f ) < 0.2f,
            "2x game speed accelerates reward display and fade" );
        int manualCallbacks = 0;
        toast.show( -1, 100, () => manualCallbacks++ );
        toast.unShowFade();
        while ( toast.gameObject.activeSelf ) yield return null;
        check( manualCallbacks == 1, "manual toast dismissal still completes once" );
    }
}
#endif

#if SWORDSMAN_CHAPTER_TESTS && DEVELOPMENT_BUILD
public sealed class SwordsmanDialogueChecks : MonoBehaviour
{
    [Serializable] sealed class Report { public List<string> passed = new List<string>(); public string error = ""; }
    readonly Report report = new Report();
    string output;
    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.AfterSceneLoad )]
    static void Install()
    {
        var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf( args, "-swordsman-dialogue-report" );
        string reportPath = i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
#if UNITY_IOS && !UNITY_EDITOR
        if ( reportPath == null )
        {
            string request = Path.Combine( Application.persistentDataPath, "dialogue-check.request" );
            if ( File.Exists( request ) )
            {
                File.Delete( request );
                reportPath = Path.Combine( Application.persistentDataPath, "dialogue-check.json" );
            }
        }
#endif
        if ( reportPath == null ) return;
        var go = new GameObject( "DialogueSpeedChecks" ); DontDestroyOnLoad( go );
        go.AddComponent<SwordsmanDialogueChecks>().output = reportPath;
    }
    IEnumerator Load( int scene )
    {
        GameSceneManager.instance.loadScene( (GameSceneType)scene, GameSceneLoadMode.Count );
        while ( GameSceneManager.instance.IsLoading || SceneManager.GetActiveScene().buildIndex != scene ) yield return null;
        yield return null;
    }
    IEnumerator Start()
    {
        var prefs = new SwordsmanDialogueVerification.Preferences();
        Directory.CreateDirectory( Path.GetDirectoryName( output ) );
        var stack = new Stack<IEnumerator>();
        stack.Push( SwordsmanDialogueVerification.Run( (ok, name) => { if ( !ok ) throw new Exception( name ); report.passed.Add( name ); },
#if UNITY_IOS && !UNITY_EDITOR
            name => ScreenCapture.CaptureScreenshot( name + ".png" ), Load ) );
#else
            name => ScreenCapture.CaptureScreenshot( Path.Combine( Path.GetDirectoryName( output ), name + ".png" ) ), Load ) );
#endif
        float deadline = Time.realtimeSinceStartup + 120;
        while ( stack.Count > 0 )
        {
            object current = null;
            try
            {
                if ( Time.realtimeSinceStartup > deadline ) throw new Exception( "Dialogue test timeout" );
                if ( !stack.Peek().MoveNext() ) { stack.Pop(); continue; }
                current = stack.Peek().Current;
                if ( current is IEnumerator ) { stack.Push( (IEnumerator)current ); continue; }
            }
            catch ( Exception e ) { report.error = e.ToString(); break; }
            yield return current;
        }
        prefs.Restore(); File.WriteAllText( output, JsonUtility.ToJson( report, true ) );
        Application.Quit( report.error.Length == 0 ? 0 : 1 );
    }
}
#endif
