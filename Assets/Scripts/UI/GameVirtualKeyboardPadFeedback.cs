using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Visual feedback only. ETCDPad continues to own all input events and movement.
public sealed class GameVirtualKeyboardPadFeedback : MonoBehaviour,
    IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerExitHandler
{
    RectTransform padRect;
    ETCDPad pad;
    Image[] faces;
    Sprite[] pieces;
    bool pressed;
    int direction = -1;

    // Five exact alpha-isolated pieces of the approved 1550x1550 skin.
    static readonly Rect[] Parts =
    {
        new Rect( 526, 931, 492, 448 ), // up
        new Rect( 923, 549, 456, 463 ), // right
        new Rect( 526, 177, 487, 450 ), // down
        new Rect( 167, 548, 450, 464 ), // left
        new Rect( 599, 609, 341, 341 ), // fixed centre
    };

    public void SetSprite( Sprite source )
    {
        if ( faces != null || source == null ) return;
        padRect = (RectTransform)transform;
        pad = GetComponent<ETCDPad>();
        faces = new Image[ Parts.Length ];
        pieces = new Sprite[ Parts.Length ];
        string[] names = { "Up", "Right", "Down", "Left", "Centre" };
        for ( int i = 0; i < Parts.Length; i++ )
        {
            Rect part = Parts[ i ];
            pieces[ i ] = Resources.Load<Sprite>( "VirtualKeyboard/Bronze/DPadPieces/" + names[ i ] );
            if ( pieces[ i ] == null )
                throw new System.InvalidOperationException( "Missing DPad piece: " + names[ i ] );
            var go = new GameObject( i == 4 ? "PadCentre" : "PadDirection" + i,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image) );
            go.layer = gameObject.layer;
            go.transform.SetParent( transform, false );
            var rect = (RectTransform)go.transform;
            // Pin the inner edge to the centre ring. Press feedback stretches
            // outward only, so no second border appears beside the neighbours.
            Vector2 pivot = i == 0 ? new Vector2( 0.5f, 0.0f ) :
                i == 1 ? new Vector2( 0.0f, 0.5f ) :
                i == 2 ? new Vector2( 0.5f, 1.0f ) :
                i == 3 ? new Vector2( 1.0f, 0.5f ) : new Vector2( 0.5f, 0.5f );
            rect.pivot = pivot;
            rect.anchorMin = rect.anchorMax = new Vector2(
                ( part.x + part.width * pivot.x ) / 1550.0f,
                ( part.y + part.height * pivot.y ) / 1550.0f );
            rect.sizeDelta = new Vector2( part.width / 1550.0f * padRect.rect.width,
                part.height / 1550.0f * padRect.rect.height );
            var image = go.GetComponent<Image>();
            image.sprite = pieces[ i ];
            image.raycastTarget = false;
            faces[ i ] = image;
        }
        var hit = new GameObject( "PadHitArea", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image) );
        hit.layer = gameObject.layer;
        hit.transform.SetParent( transform, false );
        var hitRect = (RectTransform)hit.transform;
        hitRect.anchorMin = Vector2.zero;
        hitRect.anchorMax = Vector2.one;
        hitRect.sizeDelta = Vector2.zero;
        var hitImage = hit.GetComponent<Image>();
        hitImage.color = Color.clear;
        hitImage.raycastTarget = true;
    }

    void LateUpdate()
    {
        // EasyTouch still owns this Image for its state. The transparent child
        // receives raycasts and forwards pointer events to the same ETCDPad.
        Image source = GetComponent<Image>();
        if ( source.enabled ) source.enabled = false;
    }

    void Update()
    {
#if !UNITY_IOS || UNITY_EDITOR
        if ( !pressed && Input.mousePresent )
            SetDirection( RectTransformUtility.RectangleContainsScreenPoint( padRect, Input.mousePosition )
                ? DirectionAt( Input.mousePosition, null ) : -1 );
#endif
    }

    public void OnPointerDown( PointerEventData eventData )
    {
        pressed = true;
        SetDirection( DirectionAt( eventData.position, eventData.pressEventCamera ) );
    }

    public void OnDrag( PointerEventData eventData )
    {
        if ( pressed ) SetDirection( DirectionAt( eventData.position, eventData.pressEventCamera ) );
    }

    public void OnPointerUp( PointerEventData eventData )
    {
        pressed = false;
        SetDirection( -1 );
    }

    public void OnPointerExit( PointerEventData eventData )
    {
        if ( !pressed ) SetDirection( -1 );
    }

    int DirectionAt( Vector2 screenPoint, Camera camera )
    {
        Vector2 local;
        if ( !RectTransformUtility.ScreenPointToLocalPointInRectangle( padRect, screenPoint, camera, out local ) )
            return -1;
        float halfX = padRect.rect.width / ( 2.0f * pad.buttonSizeCoef );
        float halfY = padRect.rect.height / ( 2.0f * pad.buttonSizeCoef );
        if ( pad.dPadAxisCount == ETCBase.DPadAxis.Two_Axis )
        {
            if ( Mathf.Abs( local.y ) < halfY && Mathf.Abs( local.x ) > halfX )
                return local.x > 0 ? 1 : 3;
            if ( Mathf.Abs( local.x ) < halfX && Mathf.Abs( local.y ) > halfY )
                return local.y > 0 ? 0 : 2;
            return -1;
        }
        if ( Mathf.Abs( local.x ) <= halfX && Mathf.Abs( local.y ) <= halfY ) return -1;
        return Mathf.Abs( local.x ) > Mathf.Abs( local.y )
            ? ( local.x > 0 ? 1 : 3 ) : ( local.y > 0 ? 0 : 2 );
    }

    void SetDirection( int next )
    {
        if ( faces == null || direction == next ) return;
        direction = next;
        for ( int i = 0; i < 4; i++ )
        {
            faces[ i ].rectTransform.localScale = i == direction
                ? ( i == 0 || i == 2 ? new Vector3( 1, 1.08f, 1 ) : new Vector3( 1.08f, 1, 1 ) )
                : Vector3.one;
        }
    }

}
