using UnityEngine;
using UnityEngine.UI;

#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
public sealed class SwordsmanMobileNarrativeControls : MonoBehaviour
{
    const float HoldSeconds = 0.35f;
    const float FastForwardMultiplier = 3.0f;

    Canvas canvas;
    RectTransform skipRect;
    GameObject skipButton;
    bool pressing;
    bool fastForwarding;
    bool tapCanAdvanceDialogue;
    float pressStarted;
    float previousTimeScale;
    float fastTimeScale;
    Vector2 pressPosition;

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.AfterSceneLoad )]
    static void Install()
    {
        var host = new GameObject( "SwordsmanMobileNarrativeControls" );
        DontDestroyOnLoad( host );
        host.AddComponent<SwordsmanMobileNarrativeControls>();
    }

    void Awake()
    {
        var canvasObject = new GameObject( "NarrativeSkipCanvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster) );
        canvasObject.transform.SetParent( transform, false );
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2( 1280, 800 );
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        skipButton = new GameObject( "SkipMovie", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image), typeof(Button) );
        skipButton.transform.SetParent( canvasObject.transform, false );
        skipRect = (RectTransform)skipButton.transform;
        skipRect.anchorMin = skipRect.anchorMax = skipRect.pivot = Vector2.one;
        skipRect.sizeDelta = new Vector2( 100, 44 );
        var background = skipButton.GetComponent<Image>();
        background.color = new Color( 0.08f, 0.07f, 0.06f, 0.55f );
        skipButton.GetComponent<Button>().onClick.AddListener( SkipMovie );

        var labelObject = new GameObject( "Label", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Text) );
        labelObject.transform.SetParent( skipButton.transform, false );
        var labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
#if UNITY_IOS
        // The Chinese font's visible glyphs sit slightly below the Text rect centre.
        labelRect.offsetMin = labelRect.offsetMax = new Vector2( 0f, 3f );
#else
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
#endif
        var label = labelObject.GetComponent<Text>();
#if UNITY_IOS
        label.text = "跳过";
        label.font = SwordsmanIosChineseFont.Font;
#else
        label.text = "Skip";
        label.font = Resources.GetBuiltinResource<Font>( "Arial.ttf" );
#endif
        label.fontSize = 24;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color( 1f, 0.94f, 0.82f, 0.95f );
        label.raycastTarget = false;
        skipButton.SetActive( false );
    }

    bool ChoiceVisible()
    {
        return GameMsgBoxChooseUI.instance != null && GameMsgBoxChooseUI.instance.IsShow;
    }

    bool DialogueVisible()
    {
        return GameMsgBoxUI.instance != null && GameMsgBoxUI.instance.IsShow;
    }

    bool NarrativeActive()
    {
        if ( ChoiceVisible() || GameTouchManager.instance == null || GameTouchManager.instance.IsShow )
            return false;
        if ( GameMovieManager.instance != null && GameMovieManager.instance.IsPlaying ) return false;
        return DialogueVisible() ||
            GameRPGEventManager.instance != null && GameRPGEventManager.instance.IsShow ||
            GameBattleEventManager.instance != null && GameBattleEventManager.instance.IsShow;
    }

    void SkipMovie()
    {
        if ( GameMovieManager.instance != null && GameMovieManager.instance.IsPlaying && !ChoiceVisible() )
            GameMovieManager.instance.stopMovie();
    }

    void UpdateSkipButton()
    {
        bool visible = GameMovieManager.instance != null && GameMovieManager.instance.IsPlaying && !ChoiceVisible();
        if ( skipButton.activeSelf != visible ) skipButton.SetActive( visible );
        if ( !visible ) return;
        float scale = canvas.scaleFactor;
        if ( scale <= 0f ) return;
        Rect safe = Screen.safeArea;
        skipRect.anchoredPosition = new Vector2(
            -( Screen.width - safe.xMax ) / scale - 16f,
            -( Screen.height - safe.yMax ) / scale - 16f );
    }

    void BeginFastForward()
    {
        if ( fastForwarding || !NarrativeActive() || Time.timeScale <= 0f ) return;
        previousTimeScale = Time.timeScale;
        fastTimeScale = previousTimeScale * FastForwardMultiplier;
        Time.timeScale = fastTimeScale;
        fastForwarding = true;
    }

    void EndGesture()
    {
        if ( fastForwarding && Mathf.Approximately( Time.timeScale, fastTimeScale ) )
            Time.timeScale = previousTimeScale;
        fastForwarding = false;
        pressing = false;
        tapCanAdvanceDialogue = false;
    }

    void Update()
    {
        UpdateSkipButton();
        if ( Input.touchCount != 1 ) { EndGesture(); return; }
        Touch touch = Input.GetTouch( 0 );
        if ( touch.phase == TouchPhase.Began )
        {
            EndGesture();
            if ( !NarrativeActive() ) return;
            pressing = true;
            tapCanAdvanceDialogue = DialogueVisible();
            pressPosition = touch.position;
            pressStarted = Time.unscaledTime;
            return;
        }
        if ( !pressing ) return;
        if ( !NarrativeActive() || Vector2.Distance( touch.position, pressPosition ) > 48f )
        {
            EndGesture();
            return;
        }
        float duration = Time.unscaledTime - pressStarted;
        if ( touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled )
        {
            bool advance = touch.phase == TouchPhase.Ended && !fastForwarding &&
                duration < HoldSeconds && tapCanAdvanceDialogue && DialogueVisible();
            EndGesture();
            if ( advance ) GameMsgBoxUI.instance.onClick();
            return;
        }
        if ( duration >= HoldSeconds ) BeginFastForward();
    }

    void OnApplicationFocus( bool focused )
    {
        if ( !focused ) EndGesture();
    }

    void OnDisable() { EndGesture(); }
    void OnDestroy() { EndGesture(); }
}
#endif
