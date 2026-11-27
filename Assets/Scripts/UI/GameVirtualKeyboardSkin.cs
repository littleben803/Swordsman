using UnityEngine;
using UnityEngine.UI;

// Presentation only. EasyTouch retains the input callbacks and direction-pad geometry.
public static class GameVirtualKeyboardSkin
{
    static Sprite pad, buttonA, buttonB;

    public static void ApplyMobileSafeInsets( Transform root, bool left, float touchScale )
    {
#if UNITY_IOS && !UNITY_EDITOR
        Canvas canvas = root.GetComponentInParent<Canvas>();
        if ( canvas == null ) return;
        float canvasScale = canvas.rootCanvas.scaleFactor;
        if ( canvasScale <= 0.0f ) return;
        // Insets refer to the visible PNG edges. The art has transparent margins.
        const float padArtInset = 30.0f; // 270 * about 11% transparent border
        const float buttonArtInset = 8.0f; // 96 * about 8% transparent border
        float visibleEdge = left ? padArtInset : 54.0f - ( 48.0f - buttonArtInset );
        ((RectTransform)root).anchoredPosition = new Vector2(
            left ? 22.0f - visibleEdge * touchScale : -22.0f + visibleEdge * touchScale,
            22.0f - visibleEdge * touchScale );
#endif
    }

    public static void ApplyLeft( Transform root )
    {
        if ( pad == null ) pad = Resources.Load<Sprite>( "VirtualKeyboard/Bronze/DPad" );
        var control = root.GetComponentInChildren<ETCDPad>( true );
        if ( control == null || pad == null ) return;
        control.normalSprite = control.pressedSprite = pad;
        control.GetComponent<Image>().sprite = pad;
        // Opacity is carried by the PNG: translucent faces and more solid metal details.
        control.GetComponent<Image>().color = Color.white;
        var rect = control.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2( 270, 270 );
        rect.anchoredPosition = new Vector2( 135, 135 );
        var feedback = control.GetComponent<GameVirtualKeyboardPadFeedback>();
        if ( feedback == null ) feedback = control.gameObject.AddComponent<GameVirtualKeyboardPadFeedback>();
        feedback.SetSprite( pad );
    }

    public static void ApplyRight( Transform root )
    {
        if ( buttonA == null ) buttonA = Resources.Load<Sprite>( "VirtualKeyboard/Bronze/A" );
        if ( buttonB == null ) buttonB = Resources.Load<Sprite>( "VirtualKeyboard/Bronze/B" );
        ApplyButton( root.Find( "ButtonA" ), buttonA, new Vector2( -132, 54 ) );
        ApplyButton( root.Find( "ButtonB" ), buttonB, new Vector2( -54, 132 ) );
        ApplyLabeledButton( root.Find( "ButtonA" ), "OK", 0 );
        ApplyLabeledButton( root.Find( "ButtonB" ), "ESC", 0 );
        ApplyButton( root.Find( "ButtonC" ), buttonA, Vector2.zero );
        ApplyButton( root.Find( "ButtonD" ), buttonA, Vector2.zero );
        ApplyLabeledButton( root.Find( "ButtonC" ), "", 1 );
        ApplyLabeledButton( root.Find( "ButtonD" ), "", -1 );
    }

    public static void LayoutRight( Transform root, bool paging )
    {
        ((RectTransform)root.Find( "ButtonA" )).anchoredPosition = paging ? new Vector2( -54, 54 ) : new Vector2( -132, 54 );
        ((RectTransform)root.Find( "ButtonB" )).anchoredPosition = paging ? new Vector2( -54, 162 ) : new Vector2( -54, 132 );
        ((RectTransform)root.Find( "ButtonC" )).anchoredPosition = new Vector2( -54, 378 );
        ((RectTransform)root.Find( "ButtonD" )).anchoredPosition = new Vector2( -54, 270 );
    }

    static void ApplyLabeledButton( Transform target, string letter, int pageDirection )
    {
        var image = target.GetComponent<Image>();
        image.enabled = false; // ETCButton still owns this Image and its original input callbacks.
        var go = new GameObject( "BronzeFace", typeof(RectTransform), typeof(CanvasRenderer), typeof(GameVirtualKeyboardPageFace) );
        go.layer = target.gameObject.layer;
        go.transform.SetParent( target, false );
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.sizeDelta = Vector2.zero;
        var face = go.GetComponent<GameVirtualKeyboardPageFace>();
        face.Source = image; face.PageDirection = pageDirection; face.raycastTarget = true;
        var label = target.GetComponentInChildren<Text>( true );
        label.gameObject.SetActive( true ); label.transform.SetAsLastSibling();
        label.text = letter; label.font = Resources.GetBuiltinResource<Font>( "LegacyRuntime.ttf" );
        foreach ( var effect in label.GetComponents<BaseMeshEffect>() ) effect.enabled = false;
        label.fontSize = 28; label.resizeTextForBestFit = false; label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color32( 247, 225, 168, 255 ); label.raycastTarget = false;
        label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.gameObject.SetActive( pageDirection == 0 );
        var feedback = target.GetComponent<GameVirtualKeyboardButtonFeedback>();
        feedback.Face = rect;
        feedback.Label = label.rectTransform;
    }

    static void ApplyButton( Transform target, Sprite sprite, Vector2 position )
    {
        if ( target == null || sprite == null ) return;
        var control = target.GetComponent<ETCButton>();
        if ( control == null ) return;
        control.normalSprite = control.pressedSprite = sprite;
        control.normalColor = Color.white;
        control.pressedColor = new Color( 1, 0.87f, 0.66f, 1 );
        var image = target.GetComponent<Image>();
        image.sprite = sprite;
        image.color = Color.white;
        // Letters are part of the approved skin. Keep legacy labels as inactive fallback objects.
        foreach ( Text label in target.GetComponentsInChildren<Text>( true ) ) label.gameObject.SetActive( false );
        var rect = (RectTransform)target;
        rect.sizeDelta = new Vector2( 96, 96 );
        rect.anchoredPosition = position;
        var feedback = target.GetComponent<GameVirtualKeyboardButtonFeedback>();
        if ( feedback == null ) feedback = target.gameObject.AddComponent<GameVirtualKeyboardButtonFeedback>();
    }
}
