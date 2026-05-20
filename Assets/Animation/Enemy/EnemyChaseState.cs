using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class EnemyChaseState : EnemyIState
{
    private FSM fsm;
    private Parameter p;
    

    public EnemyChaseState(FSM fsm)
    {
        this.fsm = fsm;
        p = fsm.parameter;
    }

    public void Enter()
    {
        // 完全禁用 Agent 控制
        p.agent.isStopped = true;
        p.agent.ResetPath();
        p.agent.updatePosition = false;
        p.agent.updateRotation = false;

        // 启用根运动，让动画驱动实际位移
        p.animator.applyRootMotion = true;
        fsm.useRootMotion = true;

        // 进入锁敌移动混合树
        p.animator.SetBool("OnLockPlayer", true);
        p.animator.SetFloat("Speed", p.moveSpeed);   // 可选，控制动画播放速度
    }

    public void Execute()
    {
        if (p.playerTransform == null)
        {
            fsm.ChangeState(EnemyState.Return);
            return;
        }

        Vector3 toPlayer = p.playerTransform.position - fsm.transform.position;
        toPlayer.y = 0;
        float dist = toPlayer.magnitude;
        if (dist < 0.01f) return;

        Vector3 dirToPlayer = toPlayer.normalized;

        // 1. 持续面向玩家
        Quaternion targetRot = Quaternion.LookRotation(dirToPlayer);
        fsm.transform.rotation = Quaternion.Slerp(fsm.transform.rotation, targetRot, Time.deltaTime * 8f);

        // 2. 根据距离计算移动意图（世界空间方向）
        Vector3 worldMove = Vector3.zero;
        float stopBuffer = 0.3f;

        if (dist > p.optimalAttackDistance + stopBuffer)
        {
            worldMove = dirToPlayer;                        // 向前靠近
        }
        else if (dist < p.optimalAttackDistance - stopBuffer)
        {
            worldMove = -dirToPlayer;                       // 后退保持距离
        }
        else
        {
            // 距离合适，左右游走
            float sideInput = Mathf.PerlinNoise(Time.time * 0.5f, fsm.GetInstanceID()) * 2f - 1f;
            Vector3 right = Vector3.Cross(Vector3.up, dirToPlayer).normalized;
            worldMove = right * sideInput;                  // 纯粹侧移
        }

        // 3. 转换为本地方向并归一化，传给 Blend Tree
        if (worldMove.sqrMagnitude > 0.01f)
        {
            Vector3 localDir = fsm.transform.InverseTransformDirection(worldMove.normalized);
            p.animator.SetFloat("move_X", localDir.x, 0.1f, Time.deltaTime * 5f);
            p.animator.SetFloat("move_Y", localDir.z, 0.1f, Time.deltaTime * 5f);
            
        }
        else
        {
            p.animator.SetFloat("move_X", 0f);
            p.animator.SetFloat("move_Y", 0f);
        }

        // 4. 超出追击范围 → 返回
        if (dist > p.loseChaseRange)
        {
            p.animator.SetFloat("move_X", 0f);
            p.animator.SetFloat("move_Y", 0f);
            fsm.ChangeState(EnemyState.Return);
            return;
        }

        // 5. 进入攻击/防御决策（仅在攻击距离内判断）
        if (dist <= p.meleeStartDistance)
        {
            bool canAttack = (Time.time - p.lastAttackTime) >= p.attackCooldown;

            if (canAttack)
            {
                // 发起攻击前清零移动参数
                p.animator.SetFloat("move_X", 0f);
                p.animator.SetFloat("move_Y", 0f);
                p.animator.SetFloat("Speed", 0f);
                fsm.ChangeState(EnemyState.Attack);
                return;
            }

            if (p.playerController != null && p.playerController.IsPlayerAttacking)
            {
                p.animator.SetFloat("move_X", 0f);
                p.animator.SetFloat("move_Y", 0f);
                p.animator.SetFloat("Speed", 0f);
                fsm.ChangeState(EnemyState.Defense);
                return;
            }

            // 否则继续游走/保持距离，不做任何额外处理
        }
    }

    public void Exit()
    {
        p.animator.SetBool("OnLockPlayer", false);
        p.animator.SetFloat("move_X", 0f);
        p.animator.SetFloat("move_Y", 0f);
        p.animator.applyRootMotion = false;
        fsm.useRootMotion = false;
    }
}