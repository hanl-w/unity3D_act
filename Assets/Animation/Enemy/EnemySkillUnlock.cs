using UnityEngine;

public class EnemySkillUnlock : MonoBehaviour
{
    public enum UnlockableSkill
    {
        AirGuardBreak   // 破防跳跃攻击
    }

    public UnlockableSkill skillToUnlock = UnlockableSkill.AirGuardBreak;

    public void TryUnlock()
    {
        if (SkillUnlockManager.Instance == null) return;

        switch (skillToUnlock)
        {
            case UnlockableSkill.AirGuardBreak:
                SkillUnlockManager.Instance.UnlockAirGuardBreak();
                break;
        }
    }
}