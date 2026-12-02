using UnityEngine;
using UnityEngine.UI;

public class GameBattleInfoUI : MonoBehaviour
{
    public bool right = false;

    const float Border = 0.5f;

    RectTransform yellow;
    float trackWidth;
    Text textName;
    Text textHP;
    Text textHPMax;
    int maxHP;

    void Awake()
    {
        // Both panel sprites place the nameplate above the HP separator.
        Image background = transform.Find( "background" ).GetComponent<Image>();
        background.sprite = SwordsmanHd4xSpriteResolver.Resolve( background.sprite );
        background.type = Image.Type.Filled;
        background.fillMethod = Image.FillMethod.Vertical;
        background.fillOrigin = (int)Image.OriginVertical.Bottom;
        background.fillAmount = 0.5f;
        background.raycastTarget = false;
        if ( right )
        {
            // The slash in the right panel artwork sits above the HP glyphs.
            background.rectTransform.anchoredPosition += Vector2.down * 1.3125f;
        }

        RectTransform bar = (RectTransform)transform.Find( "hpBar" );
        bar.Find( "white" ).gameObject.SetActive( false );

        Image frame = bar.gameObject.AddComponent<Image>();
        frame.color = new Color32( 199, 144, 65, 255 );
        frame.raycastTarget = false;

        trackWidth = bar.rect.width - 2 * Border;
        float trackHeight = bar.rect.height - 2 * Border;
        Image red = bar.Find( "hpRed" ).GetComponent<Image>();
        red.color = new Color32( 111, 28, 22, 255 );
        yellow = (RectTransform)bar.Find( "hpYellow" );

        // The two panels have mirrored anchors and pivots in the battle scene.
        Vector2 inset = new Vector2( right ? -Border : Border, 0 );
        red.rectTransform.anchoredPosition = inset;
        red.rectTransform.sizeDelta = new Vector2( trackWidth, trackHeight );
        yellow.anchoredPosition = inset;
        yellow.sizeDelta = red.rectTransform.sizeDelta;

        textName = transform.Find( "name" ).GetComponent<Text>();
        textHP = transform.Find( "hp" ).GetComponent<Text>();
        textHPMax = transform.Find( "maxHP" ).GetComponent<Text>();
    }

    public void setValue( int hp, int hm, string name )
    {
        maxHP = Mathf.Max( 0, hm );
        textName.text = name;
        textHPMax.text = GameDefine.getBigInt( maxHP.ToString(), true );
        setValue( hp );
    }

    public void setValue( int hp )
    {
        hp = Mathf.Clamp( hp, 0, maxHP );
        float fraction = maxHP > 0 ? (float)hp / maxHP : 0;
        yellow.SetSizeWithCurrentAnchors( RectTransform.Axis.Horizontal, trackWidth * fraction );
        textHP.text = GameDefine.getBigInt( hp.ToString(), true );
    }
}
