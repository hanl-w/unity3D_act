using UnityEngine;
using UnityEngine.UI;

public class HPBarUI : MonoBehaviour
{
    public Image fillImage;
    public Health targetHealth;

    private RectTransform fillRect;
    private float initialFillWidth;
    private static Sprite fallbackSprite;

    private void Awake()
    {
        ResolveReferences();
        ConfigureFillImage();
        Refresh();
    }

    private void OnValidate()
    {
        ResolveReferences();
        ConfigureFillImage();
    }

    private void Update()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (targetHealth == null || fillImage == null) return;

        float ratio = targetHealth.maxHealth > 0
            ? (float)targetHealth.currentHealth / targetHealth.maxHealth
            : 0f;

        SetRatio(Mathf.Clamp01(ratio));
    }

    private void ResolveReferences()
    {
        if (fillImage != null) return;

        Image[] images = GetComponentsInChildren<Image>(true);
        Image ownImage = GetComponent<Image>();
        foreach (Image image in images)
        {
            if (image != ownImage)
            {
                fillImage = image;
                return;
            }
        }

        if (images.Length > 0)
            fillImage = images[0];
    }

    private void ConfigureFillImage()
    {
        if (fillImage == null) return;

        fillRect = fillImage.rectTransform;
        initialFillWidth = Mathf.Max(initialFillWidth, fillRect.rect.width);

        if (fillImage.sprite == null)
            fillImage.sprite = GetFallbackSprite();

        fillRect.pivot = new Vector2(0f, fillRect.pivot.y);
        fillImage.type = Image.Type.Simple;
        fillImage.fillAmount = 1f;
    }

    private void SetRatio(float ratio)
    {
        if (fillRect == null)
            fillRect = fillImage.rectTransform;

        if (initialFillWidth <= 0f)
            initialFillWidth = Mathf.Max(1f, fillRect.rect.width);

        fillRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, initialFillWidth * ratio);
    }

    private static Sprite GetFallbackSprite()
    {
        if (fallbackSprite != null)
            return fallbackSprite;

        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        fallbackSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return fallbackSprite;
    }
}
