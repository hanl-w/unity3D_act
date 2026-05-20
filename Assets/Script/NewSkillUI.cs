using UnityEngine;
using System.Collections;
using TMPro;

public class NewSkillUI : MonoBehaviour
{
    public TMP_Text skillNameText;
    public float displayDuration = 3f;
    public GameObject panelRoot;
    private bool subscribed;

    private void Awake()
    {
        if (panelRoot == null && transform.childCount > 0)
            panelRoot = transform.GetChild(0).gameObject;

        if (skillNameText == null)
            skillNameText = GetComponentInChildren<TMP_Text>(true);

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void Start()
    {
        TrySubscribe();
    }

    private void TrySubscribe()
    {
        if (subscribed || SkillUnlockManager.Instance == null)
            return;

        SkillUnlockManager.Instance.onSkillUnlocked.AddListener(Show);
        subscribed = true;
    }

    private void OnDisable()
    {
        if (SkillUnlockManager.Instance != null)
            SkillUnlockManager.Instance.onSkillUnlocked.RemoveListener(Show);

        subscribed = false;
    }

    public void Show(string skillName)
    {
        if (panelRoot == null)
            return;

        if (skillNameText != null)
        {
            skillNameText.gameObject.SetActive(true);
        }

        panelRoot.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        panelRoot.SetActive(false);
    }

}
