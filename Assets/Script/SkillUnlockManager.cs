using UnityEngine;
using UnityEngine.Events;

public class SkillUnlockManager : MonoBehaviour
{
    public static SkillUnlockManager Instance { get; private set; }

    public bool airGuardBreakUnlocked = false;

    public UnityEvent<string> onSkillUnlocked = new UnityEvent<string>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void UnlockAirGuardBreak()
    {
        if (airGuardBreakUnlocked)
            return;

        airGuardBreakUnlocked = true;
        onSkillUnlocked?.Invoke("");
    }
}
