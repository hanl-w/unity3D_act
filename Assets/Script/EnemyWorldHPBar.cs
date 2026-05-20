using UnityEngine;
using UnityEngine.UI;

public class EnemyWorldHPBar : MonoBehaviour
{
    public Image fillImage;
    public Health targetHealth;
    public GameObject worldCanvas;

    private GameObject visibilityRoot;
    private Canvas visibilityCanvas;
    private PlayerController player;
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
        ResolveReferences();
        Refresh();
        UpdateVisibility();
    }

    private void ResolveReferences()
    {
        if (targetHealth == null)
            targetHealth = GetComponentInParent<Health>();

        if (fillImage == null)
        {
            Image[] images = GetComponentsInChildren<Image>(true);
            Image ownImage = GetComponent<Image>();
            foreach (Image image in images)
            {
                if (image != ownImage)
                {
                    fillImage = image;
                    break;
                }
            }

            if (fillImage == null && images.Length > 0)
                fillImage = images[0];
        }

        if (visibilityRoot == null || IsCharacterRoot(visibilityRoot))
        {
            GameObject candidate = worldCanvas;
            if (candidate == null || IsCharacterRoot(candidate))
            {
                Canvas canvas = GetComponentInChildren<Canvas>(true);
                candidate = canvas != null ? canvas.gameObject : gameObject;
            }

            visibilityRoot = candidate;
            visibilityCanvas = visibilityRoot.GetComponent<Canvas>();
        }

        if (player == null)
            player = FindObjectOfType<PlayerController>();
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

    private void Refresh()
    {
        if (targetHealth == null || fillImage == null) return;

        float ratio = targetHealth.maxHealth > 0
            ? (float)targetHealth.currentHealth / targetHealth.maxHealth
            : 0f;

        SetRatio(Mathf.Clamp01(ratio));
    }

    private void UpdateVisibility()
    {
        if (visibilityRoot == null || targetHealth == null) return;

        bool isLockedTarget = player != null
            && player.lockTarget != null
            && player.lockTarget.root == targetHealth.transform.root;

        SetVisible(!isLockedTarget);
    }

    private bool IsCharacterRoot(GameObject candidate)
    {
        return targetHealth != null && candidate == targetHealth.transform.root.gameObject;
    }

    private void SetRatio(float ratio)
    {
        if (fillRect == null)
            fillRect = fillImage.rectTransform;

        if (initialFillWidth <= 0f)
            initialFillWidth = Mathf.Max(1f, fillRect.rect.width);

        fillRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, initialFillWidth * ratio);
    }

    private void SetVisible(bool visible)
    {
        if (visibilityCanvas != null)
        {
            visibilityCanvas.enabled = visible;
            return;
        }

        if (fillImage != null)
            fillImage.enabled = visible;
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
