using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyDefenseState : EnemyIState
{
    private FSM fsm;
    private Parameter p;
    private float timer;
    private bool isGuardBroken;

    public EnemyDefenseState(FSM fsm) { this.fsm = fsm; p = fsm.parameter; }

    public void Enter()
    {
        p.agent.isStopped = true;
        p.agent.ResetPath();
        p.animator.SetBool("Defense", true);
        p.animator.SetFloat("Speed", 0);
        timer = 0f;
        isGuardBroken = false;
        p.animator.SetFloat("move_X", 0);
        p.animator.SetFloat("move_Y", 0);
    }

    public void Execute()
    {
        if (p.playerTransform != null)
        {
            Vector3 dir = p.playerTransform.position - fsm.transform.position;
            dir.y = 0;
            if (dir.magnitude > 0.1f)
                fsm.transform.rotation = Quaternion.Slerp(fsm.transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 5f);
        }
        // 检测是否被破防（触发了 GuardBreak 动画）
        AnimatorStateInfo cur = p.animator.GetCurrentAnimatorStateInfo(0);
        if (cur.IsTag("GuardBreak"))   
        {
            isGuardBroken = true;
            return;   // 等待动画播放结束
        }

        if (isGuardBroken)
        {
            // 破防动画已播放完毕（normalizedTime >= 1 或状态已退出）
            if (!cur.IsTag("GuardBreak"))
            {
                fsm.ChangeState(EnemyState.Chase);
                return;
            }
        }

        timer += Time.deltaTime;

        // 玩家停止攻击，或者防御超时
        bool playerAttacking = (p.playerController != null) && p.playerController.IsPlayerAttacking;
        if (!playerAttacking || timer >= p.defenseDuration)
        {
            fsm.ChangeState(EnemyState.Chase);
        }
    }

    public void Exit()
    {
        p.animator.SetBool("Defense", false);
    }
}