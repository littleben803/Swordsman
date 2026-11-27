using UnityEngine;
using UnityEngine.EventSystems;

// Scale only the visible face and label. ETCButton keeps its original hit rect.
public sealed class GameVirtualKeyboardButtonFeedback : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public RectTransform Face;
    public RectTransform Label;

    public void OnPointerDown( PointerEventData eventData )
    {
        SetPressed( true );
    }

    public void OnPointerUp( PointerEventData eventData )
    {
        SetPressed( false );
    }

    public void OnPointerExit( PointerEventData eventData )
    {
        SetPressed( false );
    }

    void OnDisable()
    {
        SetPressed( false );
    }

    void SetPressed( bool pressed )
    {
        Vector3 scale = pressed ? Vector3.one * 1.08f : Vector3.one;
        if ( Face != null ) Face.localScale = scale;
        if ( Label != null ) Label.localScale = scale;
    }
}
