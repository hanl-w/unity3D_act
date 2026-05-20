using UnityEngine;

public class LockTargetHPManager : MonoBehaviour
{
    public PlayerController playerController;
    public HPBarUI targetHPBar;
    public GameObject targetHPBarParent;

    private void Awake()
    {
        ResolveReferences();
        SetTargetBarVisible(false);
    }

    private void Update()
    {
        ResolveReferences();

        if (playerController == null || playerController.lockTarget == null)
        {
            if (targetHPBar != null)
                targetHPBar.targetHealth = null;

            SetTargetBarVisible(false);
            return;
        }

        Health targetHealth = playerController.lockTarget.root.GetComponentInChildren<Health>();
        if (targetHealth == null || targetHPBar == null)
        {
            SetTargetBarVisible(false);
            return;
        }

        targetHPBar.targetHealth = targetHealth;
        targetHPBar.Refresh();
        SetTargetBarVisible(true);
    }

    private void ResolveReferences()
    {
        if (playerController == null)
            playerController = FindObjectOfType<PlayerController>();

        if (targetHPBar == null)
        {
            if (targetHPBarParent != null)
                targetHPBar = targetHPBarParent.GetComponentInChildren<HPBarUI>(true);
            else
                targetHPBar = FindTargetHPBar();
        }

        if (targetHPBarParent == null && targetHPBar != null)
            targetHPBarParent = targetHPBar.gameObject;
    }

    private void SetTargetBarVisible(bool visible)
    {
        if (targetHPBarParent != null && targetHPBarParent.activeSelf != visible)
            targetHPBarParent.SetActive(visible);
    }

    private HPBarUI FindTargetHPBar()
    {
        HPBarUI[] bars = GetComponentsInChildren<HPBarUI>(true);
        foreach (HPBarUI bar in bars)
        {
            string objectName = bar.gameObject.name.ToLowerInvariant();
            if (objectName.Contains("enemy") || objectName.Contains("target"))
                return bar;
        }

        return bars.Length > 0 ? bars[0] : null;
    }
}
