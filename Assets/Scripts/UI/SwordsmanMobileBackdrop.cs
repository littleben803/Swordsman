using UnityEngine;
using UnityEngine.UI;

// Only the backdrop grows to the mobile display. Foreground UI keeps its original layout.
public static class SwordsmanMobileBackdrop
{
    public static void FillScreen(Image image)
    {
        if (!Application.isMobilePlatform || image == null) return;

        if (Screen.width <= 0 || Screen.height <= 0) return;
        RectTransform rect = image.rectTransform;
        // The scene UI has its own 320x200 logical space and a scaled parent.
        // Its original height already fills the display; only the sides need widening.
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            rect.rect.height * Screen.width / Screen.height);
        image.preserveAspect = false;
    }
}
